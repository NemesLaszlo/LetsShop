using System.Text.Json;
using System.Text.Json.Serialization;
using CommonLibraries;
using CommonLibraries.Core.ErrorHandling.DTOs;
using CommonLibraries.Core.Services.Request;
using LetsShop.Authorization;
using LetsShop.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Controllers;
using Microsoft.OpenApi;

namespace LetsShop;

/// <summary>How the application answers: JSON, errors, headers, the frontend and the description of the API.</summary>
internal static class ApiSetup
{
    private const string FrontendFolder = "Frontend";

    // Paths of the server itself. Everything else belongs to the router of the frontend.
    private static readonly string[] serverPaths = ["/api", "/health"];

    public static void AddApi(this IServiceCollection services, IConfiguration configuration)
    {
        // Until CommonLibraries is fixed: with views, because its AddBaseServices needs them without adding them.
        services.AddControllersWithViews().AddJsonOptions(options => setJson(options.JsonSerializerOptions));
        // The same for answers outside the controllers, and for the description of the API.
        services.ConfigureHttpJsonOptions(options => setJson(options.SerializerOptions));
        // One form for all errors: the filters below answer, not [ApiController].
        services.Configure<ApiBehaviorOptions>(options =>
        {
            options.SuppressModelStateInvalidFilter = true;
            options.SuppressMapClientErrors = true;
        });
        // Errors and input that is not valid, for every controller.
        services.Common().AddMvcFilters(filters => filters
            .SetUnhandledExceptionHandler(errorFor)
            .SetInvalidInputHandler((_, state) => Errors.InvalidInput("The input is not valid.",
                state.Where(s => s.Value!.Errors.Count > 0).ToDictionary(s => s.Key, s => s.Value!.Errors.Select(e => e.ErrorMessage)))));
        // The section SecurityHeaders.
        services.Common().AddSecurityHeaders(configuration);
        // The section HttpSettings:Cors.
        services.Common().AddCors(cors => cors.SetDefault(configuration));
        // The built frontend in wwwroot. The names of its files hold a hash of their content, so a browser may keep them.
        services.Common().AddFrontend(frontend =>
        {
            frontend.RootFolder = FrontendFolder;
            frontend.CacheFor = TimeSpan.FromDays(365);
        });
        // Who sends a request: nobody has an account yet.
        NoLogin.Add(services);
        // Who may do what: a policy for each permission.
        services.AddPermissionPolicies();
        // How often: orders, payments and baskets.
        services.AddRequestLimits();
        // The description of the API, from which the frontend builds its client. Every operation gets a name and the form of the errors.
        services.AddOpenApi(options => options.AddOperationTransformer(async (operation, context, cancelToken) =>
        {
            if (context.Description.ActionDescriptor is ControllerActionDescriptor action)
                operation.OperationId = $"{action.ControllerName}_{action.ActionName}";
            var error = await context.GetOrCreateSchemaAsync(typeof(ErrorResponseDTO<ErrorCode>), null, cancelToken);
            context.Document!.AddComponent("ErrorResponseDTO", error);
            operation.Responses!["default"] = new OpenApiResponse
            {
                Description = "Any error",
                Content = new Dictionary<string, OpenApiMediaType>
                {
                    ["application/json"] = new() { Schema = new OpenApiSchemaReference("ErrorResponseDTO", context.Document) }
                }
            };
        }));
    }

    // One form for each value, so the description of the API can name it: the name of an enum and not its number, and no numbers in quotes.
    private static void setJson(JsonSerializerOptions options)
    {
        options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
        options.NumberHandling = JsonNumberHandling.Strict;
    }

    public static void UseApi(this WebApplication app)
    {
        // First, so every answer has them, also an error and a file.
        app.Common().UseSecurityHeaders();
        // Before everything that can fail.
        app.UseExceptionHandler(new ExceptionHandlerOptions
        {
            ExceptionHandler = context =>
            {
                var error = errorFor(context.Features.Get<IExceptionHandlerFeature>()!.Error);
                context.Response.StatusCode = error.StatusCode;
                return writeErrorAsync(context, error);
            },
            // The mistake of a caller is no error of the application, and nobody should be able to fill the log with stack traces.
            SuppressDiagnosticsCallback = failed => failed.Exception is BadHttpRequestException or AppException
        });
        // An answer without a body, such as 401 or 404, gets the usual error. Only below the paths of the server: the rest are pages.
        app.UseWhen(context => serverPaths.Any(p => context.Request.Path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase)),
            server => server.UseStatusCodePages(context => errorFor(context.HttpContext.Response.StatusCode) is { } error
                ? writeErrorAsync(context.HttpContext, error)
                : Task.CompletedTask));
        // Before the routing: files need no login.
        if (hasFrontend(app))
            app.Common().UseFrontend();
        else
            app.Logger.LogInformation("There is no built frontend in wwwroot/{Folder}, so only the API is served", FrontendFolder);
        if (app.Environment.IsDevelopment())
        {
            app.MapOpenApi().AllowAnonymous();
            app.UseSwaggerUI(page => page.SwaggerEndpoint("/openapi/v1.json", "LetsShop"));
        }
        app.UseRouting();
        // After the routing, because an endpoint can have rules of its own, and before the login: a browser asks for the rules without one.
        app.Common().UseCors();
        app.UseAuthorization();
        // After the login: a limit counts for an account.
        app.UseRateLimiter();
    }

    /// <summary>Answers what no endpoint knows: with an error below the paths of the server, otherwise with the page of the frontend.</summary>
    public static void MapUnknownPaths(this WebApplication app)
    {
        foreach (var path in serverPaths)
            app.MapFallback($"{path}/{{**rest}}", context =>
            {
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                return Task.CompletedTask;
            }).AllowAnonymous();
        if (hasFrontend(app))
            app.MapFrontendFallback().AllowAnonymous();
    }

    private static bool hasFrontend(WebApplication app) =>
        app.Environment.WebRootFileProvider.GetFileInfo($"{FrontendFolder}/index.html").Exists;

    private static AppException errorFor(Exception exception) => exception switch
    {
        // From a filter that runs before the action. Those of an action have their answer already.
        AppException error => error,
        // Kestrel and MVC throw this one for a request that is too large or broken, and it knows its status.
        BadHttpRequestException { StatusCode: < 500 } bad => Errors.InvalidInput(
            bad.StatusCode == StatusCodes.Status413PayloadTooLarge ? "The request is too large." : "The request is not valid.", status: bad.StatusCode),
        _ => Errors.Unexpected()
    };

    private static AppException? errorFor(int statusCode) => statusCode switch
    {
        StatusCodes.Status401Unauthorized => Errors.LoginRequired(),
        StatusCodes.Status403Forbidden => Errors.Forbidden(),
        StatusCodes.Status404NotFound => Errors.NotFound("There is nothing at this address."),
        StatusCodes.Status405MethodNotAllowed or StatusCodes.Status406NotAcceptable or StatusCodes.Status415UnsupportedMediaType =>
            Errors.InvalidInput("The address does not take this kind of request."),
        StatusCodes.Status429TooManyRequests => Errors.TooManyRequests(),
        _ => null
    };

    // The status stays as it is: 405 and 415 are more exact than the code of the error.
    private static Task writeErrorAsync(HttpContext context, AppException error)
    {
        var body = error.BuildDto(context.RequestServices.GetRequiredService<IRequestIdService>().RequestId);
        return context.Response.WriteAsJsonAsync(body, body.GetType(), context.RequestAborted);
    }
}
