using CommonLibraries;
using CommonLibraries.AspNetCore.Cli;
using CommonLibraries.AspNetCore.Services.AppSettingsPatch;
using LetsShop.Authorization;
using LetsShop.Common;
using LetsShop.Common.Settings;
using LetsShop.Database;
using LetsShop.Services.App;
using LetsShop.Services.App.Services.AppInit;
using LetsShop.Services.App.Services.Health;
using LetsShop.Services.Baskets;
using LetsShop.Services.Catalog;
using LetsShop.Services.DemoData;
using LetsShop.Services.Email;
using LetsShop.Services.FileStorage;
using LetsShop.Services.Orders;
using LetsShop.Services.Payments;
using LetsShop.Startup;
using Microsoft.AspNetCore.Mvc;

namespace LetsShop;

public class Program
{
    private const string FrontendFolder = "Frontend";

    public static async Task<int> Main(string[] args)
    {
        // read the command line: "LetsShop database migrations list" runs a command, and without one the web application starts.
        // A setting without a value, such as "--Name=", is left out, because the parser would refuse it
        var command = CliHelper.Parse([.. args.Where(arg => !arg.EndsWith('='))],
            cli => cli.AddDatabaseCliOptions<InternalDbType>(AppDbFactory.CreateForCommand));
        if (command.Result == CliParseResultType.CliError)
            return 1;

        // decide what to run, and what has to be initialized for it
        var startupInfo = command.CliAction == null ? StartupInfo.RunWebApp() : StartupInfo.RunCli(command.CliAction);

        WebApplication? app = null;
        try
        {
            app = createApp(args, startupInfo.InitFlags);
            await initApp(app, startupInfo.InitFlags);
            return await startupInfo.Action(app);
        }
        catch (Exception ex) when (ex is not HostAbortedException) // "dotnet ef" ends the program with this one
        {
            return await StartFailure.ReportAsync(app, ex);
        }
    }

    /// <summary>Reads the settings and registers all services. Nothing connects to anything here.</summary>
    private static WebApplication createApp(string[] args, InitFlag[] initFeatures)
    {
        // the published application finds its settings from wherever it is started. Only that one has the template
        var isPublished = File.Exists(Path.Combine(AppContext.BaseDirectory, "appsettings.template.json"));
        var builder = WebApplication.CreateBuilder(new WebApplicationOptions
        {
            // settings count after a restart, so a half-finished edit does not reach an application that is in use
            Args = ["--hostBuilder:reloadConfigOnChange=false", .. args],
            ContentRootPath = isPublished ? AppContext.BaseDirectory : null
        });
        // relative paths in the settings start in the folder of the application
        Directory.SetCurrentDirectory(builder.Environment.ContentRootPath);

        // add the settings that a new version brought to appsettings.json
        if (isPublished)
            builder.Common().ConfigureAppSettingsPatch();
        // stop here when a setting is wrong
        SettingsCheck.ThrowIfWrong(builder.Configuration, builder.Environment);
        if (initFeatures.Contains(InitFlag.ListenUrls))
        {
            builder.Common().ConfigureListenUrls();
            DefaultPortSettings.ClearWhenUrlsAreConfigured(builder.WebHost, builder.Configuration);
        }
        builder.Common().ConfigureStandardLogging();

        var initStarted = DateTime.UtcNow;

        #region ConfigureServices

        var services = builder.Services;
        var config = builder.Configuration;
        var env = builder.Environment;

        // add database
        var database = services.AddDatabase(config);
        // add cache
        services.Common().Cache.AddCache(config);
        // add all common services
        services.Common().AddBaseServices();
        // add the settings that several features read
        services.AddFeatureSettings(config);
        // add app service
        services.AddAppService<AppDb>(initStarted, database.Type, database.Server, database.Name, env);
        // add file storage
        services.AddFileStorage(config);
        // add email, and the mails about orders
        services.AddEmail<AppDb>(config);
        // add products, their pictures, brands and types
        services.AddCatalog<AppDb>();
        // add baskets
        services.AddBaskets<AppDb>();
        // add addresses, delivery methods, checkout and orders
        services.AddOrders<AppDb>();
        // add payments: Stripe or simulated ones, refunds and disputes
        services.AddPayments<AppDb>(config);
        // add demo data
        services.AddDemoData<AppDb>();

        // add security headers
        services.Common().AddSecurityHeaders(config);
        // add cors
        services.Common().AddCors(cors => cors.SetDefault(config));
        // add the login. Nobody has an account yet, so it signs nobody in
        NoLogin.Add(services);
        // add a policy for each permission
        services.AddPermissionPolicies();
        // add limits for the number of requests: orders, payments and baskets
        services.AddRequestLimits();
        // add swagger. The build adds the texts of the endpoints only when it finds a lambda here
        if (config.GetValue<bool>("Swagger:Enabled"))
            services.AddOpenApi(options => OpenApiSetup.Configure(options));

        // add controllers. The filters answer all errors in one form, so [ApiController] must not do it first
        services.AddMvc().AddJsonOptions(options => JsonSetup.Configure(options.JsonSerializerOptions));
        services.ConfigureHttpJsonOptions(options => JsonSetup.Configure(options.SerializerOptions));
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressModelStateInvalidFilter = true;
            options.SuppressMapClientErrors = true;
        });
        var detailedExceptions = config.GetValue<bool>("UseDetailedExceptions");
        services.Common().AddMvcFilters(filters => filters
            .SetUnhandledExceptionHandler(ex => ErrorAnswers.For(ex, detailedExceptions))
            .SetInvalidInputHandler((_, state) => ErrorAnswers.ForInvalidInput(state)));

        // add frontend. The names of its files hold a hash of their content, so a browser may keep them
        services.Common().AddFrontend(frontend =>
        {
            frontend.RootFolder = FrontendFolder;
            frontend.CacheFor = TimeSpan.FromDays(365);
        });

        #endregion

        return builder.Build();
    }

    /// <summary>Does what has to be done before the first request. The flags say which parts are needed.</summary>
    private static async Task initApp(WebApplication app, InitFlag[] initFeatures)
    {
        #region InitApp

        if (initFeatures.Contains(InitFlag.CoreDependencies))
        {
            using var scope = app.Services.CreateScope();
            var appInitService = scope.ServiceProvider.GetRequiredService<IAppInitService>();

            // log what the application uses
            scope.ServiceProvider.GetService<IAppSettingsPatchService>()?.LogEntries(app.Logger);
            appInitService.StartupStarting();
            MultiNodeAdvice.Log(app.Configuration, app.Logger);
            app.Services.LogPaymentMode(app.Logger);

            // create the folder for files
            app.Services.PrepareFileStorage();
            // migrate database
            await appInitService.MigrateDatabaseAsync(scope);
            // create the counters of the orders. This stops when the orders have another currency than the settings
            await app.Services.InitializeOrdersAsync();
            // initialize cache
            await appInitService.InitializeCacheAsync();
        }

        #endregion

        #region Middlewares

        if (initFeatures.Contains(InitFlag.MiddleWares))
        {
            // security headers come first, so every answer has them, also an error and a file
            app.Common().UseSecurityHeaders();
            app.UseErrorAnswers();

            // serve frontend files
            var hasFrontend = app.Environment.WebRootFileProvider.GetFileInfo($"{FrontendFolder}/index.html").Exists;
            if (hasFrontend)
                app.Common().UseFrontend();
            else
                app.Logger.LogInformation("There is no built frontend in wwwroot/{Folder}, so only the API is served", FrontendFolder);

            // swagger
            if (app.Configuration.GetValue<bool>("Swagger:Enabled"))
            {
                app.MapOpenApi().AllowAnonymous();
                app.UseSwaggerUI(page => page.SwaggerEndpoint("/openapi/v1.json", "LetsShop"));
            }

            app.UseRouting();
            app.Common().UseCors();
            app.UseAuthorization();
            // after the login, because a limit counts for an account
            app.UseRateLimiter();

            // every controller needs a login, unless it is on the list of public endpoints in Backend/CLAUDE.md
            app.MapControllers().RequireAuthorization();
            app.MapHealthEndpoints();

            // what nothing above knows: an error below the paths of the server, otherwise the page of the frontend
            app.MapUnknownServerPaths();
            if (hasFrontend)
                app.MapFrontendFallback().AllowAnonymous();
        }

        #endregion
    }
}
