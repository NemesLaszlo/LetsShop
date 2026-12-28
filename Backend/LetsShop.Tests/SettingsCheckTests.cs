using CommonLibraries;
using CommonLibraries.AspNetCore.SecurityHeaders;
using LetsShop.Common.Settings;
using LetsShop.Services.Email.Settings;
using LetsShop.Services.FileStorage.Settings;
using LetsShop.Services.Payments.Settings;
using LetsShop.Startup;
using LetsShop.Tests.Infrastructure;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Serilog.Events;

namespace LetsShop.Tests;

[Parallelizable(ParallelScope.All)]
public class SettingsCheckTests
{
    [Test]
    public void The_shipped_settings_and_no_settings_at_all_are_fine()
    {
        Assert.That(find(), Is.Empty);
        using var app = new TestApp();
        Assert.That(SettingsCheck.FindProblems(app.Services.GetRequiredService<IConfiguration>(), app.Environment), Is.Empty);
    }

    [TestCase("ConnectionStrings:InternalDbType=Oracle", "ConnectionStrings:InternalDbType is \"Oracle\", but it has to be one of Sqlite, MsSql, Postgres, MySql.")]
    [TestCase("ConnectionStrings:InternalDbType=1", "ConnectionStrings:InternalDbType is \"1\", but it has to be one of Sqlite, MsSql, Postgres, MySql.")]
    [TestCase("ConnectionStrings:InternalDbType=mysql", "ConnectionStrings:InternalDbType is \"MySql\", but ConnectionStrings:InternalDb is empty.")]
    [TestCase("ConnectionStrings:InternalDbType=MsSql;ConnectionStrings:InternalDb=Data Source=database.db",
        "ConnectionStrings:InternalDbType is \"MsSql\", but ConnectionStrings:InternalDb still names a file of SQLite.")]
    [TestCase("ConnectionStrings:MySqlServerVersion=eight", "ConnectionStrings:MySqlServerVersion has to be a version, such as 8.4.0.")]
    [TestCase("FileStorage:Physical:RootPath=", "FileStorage:Type is \"Physical\", but FileStorage:Physical:RootPath is empty.")]
    [TestCase("Swagger:Enabled=yes", "Swagger:Enabled has to be true or false.")]
    [TestCase("UseDetailedExceptions=yes", "UseDetailedExceptions has to be true or false.")]
    [TestCase("ConnectionStrings:Schema=app", "ConnectionStrings:InternalDbType is \"Sqlite\", which has no schemas, but ConnectionStrings:Schema is set.")]
    [TestCase("CacheSettings:Type=MySql", "CacheSettings:Type is \"MySql\", but it has to be one of InMemory, Redis.")]
    [TestCase("CacheSettings:Type=None", "CacheSettings:Type is \"None\", but it has to be one of InMemory, Redis.")]
    [TestCase("CacheSettings:Type=Redis", "CacheSettings:Type is \"Redis\", but CacheSettings:RedisCacheSettings:Configuration is empty.")]
    [TestCase("FileStorage:Type=Ftp",
        "FileStorage:Type is \"Ftp\", but it has to be one of Physical, AzureBlob, AmazonS3, Minio, Box, SharePoint, GoogleCloudStorage.")]
    [TestCase("FileStorage:Type=GoogleCloudStorage", "FileStorage:Type is \"GoogleCloudStorage\", but FileStorage:GoogleCloudStorage:BucketName is empty.")]
    [TestCase("FileStorage:Type=GoogleCloudStorage;FileStorage:GoogleCloudStorage:BucketName=b;FileStorage:GoogleCloudStorage:ClientEmail=a@b.c",
        "FileStorage:GoogleCloudStorage needs both ClientEmail and PrivateKey, or none of them.")]
    [TestCase("FileStorage:Type=AzureBlob;FileStorage:AzureBlob:AccountName=a;FileStorage:AzureBlob:AccountKey=c2VjcmV0",
        "FileStorage:Type is \"AzureBlob\", but FileStorage:AzureBlob:ContainerName is empty.")]
    [TestCase("EmailSettings:SmtpHost=mail;HttpSettings:PublicUrl=https://shop.example.com", "EmailSettings:SmtpHost is set, but EmailSettings:FromEmail is empty.")]
    [TestCase("EmailSettings:SmtpHost=mail;HttpSettings:PublicUrl=https://shop.example.com;EmailSettings:FromEmail=nobody", "EmailSettings:FromEmail is \"nobody\", which is not an email address.")]
    [TestCase("EmailSettings:SmtpHost=mail;HttpSettings:PublicUrl=https://shop.example.com;EmailSettings:FromEmail=a@example.com;EmailSettings:SmtpUser=u", "EmailSettings:SmtpUser is set, but EmailSettings:SmtpPassword is empty.")]
    [TestCase("EmailSettings:SmtpHost=mail;HttpSettings:PublicUrl=https://shop.example.com;EmailSettings:FromEmail=a@example.com;EmailSettings:SmtpPassword=p", "EmailSettings:SmtpPassword is set, but EmailSettings:SmtpUser is empty.")]
    [TestCase("EmailSettings:SmtpHost=mail;HttpSettings:PublicUrl=https://shop.example.com;EmailSettings:FromEmail=a@example.com;EmailSettings:SmtpPort=0", "EmailSettings:SmtpPort is 0, but a port is a number from 1 to 65535.")]
    [TestCase("EmailSettings:SmtpHost=mail;EmailSettings:FromEmail=a@example.com", "EmailSettings:SmtpHost is set, but HttpSettings:PublicUrl is empty.")]
    [TestCase("HttpSettings:PublicUrl=shop.example.com",
        "HttpSettings:PublicUrl is \"shop.example.com\", but it has to be an address such as https://letsshop.example.com.")]
    [TestCase("HttpSettings:PublicUrl=https://example.com/?shop=1",
        "HttpSettings:PublicUrl is \"https://example.com/?shop=1\", but it has to be an address such as https://letsshop.example.com.")]
    [TestCase("EmailSettings:Encryption=Ssl", "EmailSettings:Encryption is \"Ssl\", but it has to be one of Auto, StartTls, Tls, None.")]
    [TestCase("HttpSettings:Urls:0=localhost:5200", "HttpSettings:Urls has \"localhost:5200\", but an address looks like http://localhost:8080.")]
    [TestCase("HttpSettings:Urls=http://+:8080",
        "HttpSettings:Urls is a list, so its first value belongs to HttpSettings:Urls:0, or HttpSettings__Urls__0 as an environment variable.")]
    [TestCase("HttpSettings:Cors:AllowOrigins=https://a.example.com",
        "HttpSettings:Cors:AllowOrigins is a list, so its first value belongs to HttpSettings:Cors:AllowOrigins:0, or HttpSettings__Cors__AllowOrigins__0 as an environment variable.")]
    [TestCase("HttpSettings:Cors:MaxAgeSeconds=abc", "HttpSettings:Cors:MaxAgeSeconds has to be a whole number.")]
    [TestCase("CacheSettings:InMemoryCacheSettings:MaxCacheSize=50",
        "CacheSettings:InMemoryCacheSettings:MaxCacheSize has to be a size with its unit, such as 500kb, 50mb or 1gb.")]
    [TestCase("SecurityHeaders:Frame:Value=abc", "SecurityHeaders:Frame:Value has to be one of Deny, SameOrigin.")]
    [TestCase("SecurityHeaders:Frame:Enabled=abc", "SecurityHeaders:Frame:Enabled has to be true or false.")]
    [TestCase("SecurityHeaders:StrictTransportSecurity:MaxAge=abc",
        "SecurityHeaders:StrictTransportSecurity:MaxAge has to be a length of time, such as 12:00:00 or 365.00:00:00.")]
    [TestCase("HttpSettings:Urls:0=http://localhost:1;HttpSettings:Cors:AllowCredentials=", "HttpSettings:Cors:AllowCredentials has to be true or false.")]
    [TestCase("FileStorage:Minio:UseSSL=abc", "FileStorage:Minio:UseSSL has to be true or false.")]
    [TestCase("EmailSettings:SmtpPort=abc", "EmailSettings:SmtpPort has to be a whole number.")]
    [TestCase("EmailSettings:SmtpPort=", "EmailSettings:SmtpPort has to be a whole number.")]
    [TestCase("ShopSettings:Currency=xyz",
        "ShopSettings:Currency is \"xyz\", but it has to be one of usd, eur, gbp, chf, cad, aud, nzd, sek, nok, dkk, pln, czk, huf, ron, jpy.")]
    [TestCase("ShopSettings:Currency=USD",
        "ShopSettings:Currency is \"USD\", but it has to be one of usd, eur, gbp, chf, cad, aud, nzd, sek, nok, dkk, pln, czk, huf, ron, jpy.")]
    [TestCase("ShopSettings:Countries=", "ShopSettings:Countries is empty, but the shop has to ship to at least one country, such as US.")]
    [TestCase("ShopSettings:Countries=usa",
        "ShopSettings:Countries has \"USA\", but a country is a code of two letters, and commas stand between them: US,CA.")]
    [TestCase("ShopSettings:Countries=US,",
        "ShopSettings:Countries has \"\", but a country is a code of two letters, and commas stand between them: US,CA.")]
    [TestCase("ShopSettings:Countries=US,US", "ShopSettings:Countries has US more than once.")]
    [TestCase("ShopSettings:Countries=US, us", "ShopSettings:Countries has US more than once.")]
    [TestCase("ShopSettings:ReservationMinutes=4", "ShopSettings:ReservationMinutes has to be a number from 5 to 120.")]
    [TestCase("ShopSettings:ReservationMinutes=121", "ShopSettings:ReservationMinutes has to be a number from 5 to 120.")]
    [TestCase("ShopSettings:ReservationMinutes=half an hour", "ShopSettings:ReservationMinutes has to be a whole number.")]
    [TestCase("ShopSettings:SellerEmail=nobody", "ShopSettings:SellerEmail is \"nobody\", which is not an email address.")]
    [TestCase("ShopSettings:SellerEmail=Orders <orders@example.com>",
        "ShopSettings:SellerEmail is \"Orders <orders@example.com>\", which is not an email address.")]
    [TestCase("ShopSettings:ReturnsUrl=http://example.com/returns",
        "ShopSettings:ReturnsUrl is \"http://example.com/returns\", but it has to be an address that starts with https: or mailto:.")]
    [TestCase("ShopSettings:ReturnsUrl=javascript:alert(1)",
        "ShopSettings:ReturnsUrl is \"javascript:alert(1)\", but it has to be an address that starts with https: or mailto:.")]
    [TestCase("ShopSettings:ReturnsUrl=/returns",
        "ShopSettings:ReturnsUrl is \"/returns\", but it has to be an address that starts with https: or mailto:.")]
    [TestCase("ShopSettings:DemoPayment=true",
        "ShopSettings:DemoPayment is true, but the environment is \"Production\", and it is only for Development and Demo.")]
    [TestCase("ShopSettings:DemoPayment=yes", "ShopSettings:DemoPayment has to be true or false.")]
    [TestCase("DemoData:Enabled=true", "DemoData:Enabled is true, but the environment is \"Production\", and it is only for Development and Demo.")]
    [TestCase("DemoData:Enabled=yes", "DemoData:Enabled has to be true or false.")]
    [TestCase("StripeSettings:SecretKey=sk_test_fake", "StripeSettings:SecretKey is set, but StripeSettings:PublishableKey is empty.")]
    [TestCase("StripeSettings:PublishableKey=pk_test_fake", "StripeSettings:PublishableKey is set, but StripeSettings:SecretKey is empty.")]
    [TestCase("StripeSettings:WebhookSecret=whsec_fake",
        "StripeSettings:WebhookSecret is set, but StripeSettings:SecretKey and StripeSettings:PublishableKey are empty.")]
    [TestCase("StripeSettings:SecretKey=sk_live_fake;StripeSettings:PublishableKey=pk_test_fake;StripeSettings:WebhookSecret=whsec_fake",
        "StripeSettings:SecretKey is a live key, but StripeSettings:PublishableKey is a test key. Both have to be of the same mode.")]
    [TestCase("StripeSettings:SecretKey=rk_test_fake;StripeSettings:PublishableKey=pk_live_fake",
        "StripeSettings:SecretKey is a test key, but StripeSettings:PublishableKey is a live key. Both have to be of the same mode.")]
    [TestCase("StripeSettings:SecretKey=sk_live_fake;StripeSettings:PublishableKey=pk_live_fake",
        "StripeSettings:SecretKey is a live key, but StripeSettings:WebhookSecret is empty.")]
    [TestCase("StripeSettings:SecretKey=rk_live_fake;StripeSettings:PublishableKey=pk_live_fake",
        "StripeSettings:SecretKey is a live key, but StripeSettings:WebhookSecret is empty.")]
    [TestCase("StripeSettings:SecretKey=sk_live_fake;StripeSettings:PublishableKey=pk_live_fake;StripeSettings:WebhookSecret=whsec_fake;"
        + "StripeSettings:ApiUrl=http://localhost:1", "StripeSettings:SecretKey is a live key, but StripeSettings:ApiUrl is set, which is only for tests.")]
    [TestCase("StripeSettings:ApiUrl=localhost:1", "StripeSettings:ApiUrl has to be an address such as http://localhost:12111.")]
    public void A_contradiction_gets_one_sentence(string settings, string expected) =>
        Assert.That(find(settings.Split(';')), Is.EqualTo(new[] { expected }));

    [TestCase("SecretKey", "pk_test_hidden", "sk_test_ or sk_live_ or rk_test_ or rk_live_")]
    [TestCase("SecretKey", "sk_hidden", "sk_test_ or sk_live_ or rk_test_ or rk_live_")]
    [TestCase("SecretKey", "sk_test_", "sk_test_ or sk_live_ or rk_test_ or rk_live_")]
    [TestCase("SecretKey", "sk_test_hidden\n", "sk_test_ or sk_live_ or rk_test_ or rk_live_")]
    [TestCase("PublishableKey", "sk_live_hidden", "pk_test_ or pk_live_")] // every visitor would get it
    [TestCase("WebhookSecret", "sk_test_hidden", "whsec_")]
    public void A_key_with_another_beginning_is_refused_and_not_shown(string setting, string key, string beginnings) =>
        Assert.That(find($"StripeSettings:{setting}={key}"), Is.EqualTo(new[]
        {
            $"StripeSettings:{setting} has to begin with {beginnings} and must not contain spaces or line breaks."
        }));

    [TestCase("ShopSettings:Countries=us, CA,MX")]
    [TestCase("ShopSettings:Currency=jpy;ShopSettings:ReservationMinutes=5")]
    [TestCase("ShopSettings:ReservationMinutes=120;ShopSettings:SellerEmail=orders@example.com")]
    [TestCase("ShopSettings:ReturnsUrl=https://example.com/returns")]
    [TestCase("ShopSettings:ReturnsUrl=mailto:orders@example.com")]
    [TestCase("StripeSettings:SecretKey=sk_test_fake;StripeSettings:PublishableKey=pk_test_fake")]
    [TestCase("StripeSettings:SecretKey=rk_test_fake;StripeSettings:PublishableKey=pk_test_fake;StripeSettings:ApiUrl=http://localhost:1")]
    [TestCase("StripeSettings:SecretKey=rk_live_fake;StripeSettings:PublishableKey=pk_live_fake;StripeSettings:WebhookSecret=whsec_fake")]
    public void A_shop_that_fits_together_is_fine(string settings) => Assert.That(find(settings.Split(';')), Is.Empty);

    [TestCase("Development", 0)]
    [TestCase("demo", 0)]
    [TestCase("Staging", 2)]
    public void What_is_only_for_trying_belongs_to_two_environments(string environment, int problems) =>
        Assert.That(findIn(environment, "ShopSettings:DemoPayment=true", "DemoData:Enabled=true"), Has.Count.EqualTo(problems));

    [Test]
    public void Every_wrong_setting_of_the_shop_is_reported_at_once() =>
        Assert.That(find("ShopSettings:Currency=xyz", "ShopSettings:Countries=", "ShopSettings:ReservationMinutes=4", "ShopSettings:SellerEmail=x",
            "ShopSettings:ReturnsUrl=x"), Has.Count.EqualTo(5));

    [TestCase("AmazonS3", 4)]
    [TestCase("AzureBlob", 3)]
    [TestCase("Minio", 4)]
    [TestCase("Box", 6)]
    [TestCase("SharePoint", 5)]
    public void Each_missing_setting_of_a_file_store_is_named(string type, int count)
    {
        var problems = find($"FileStorage:Type={type}");
        Assert.That(problems, Has.Count.EqualTo(count));
        Assert.That(problems, Has.All.StartsWith($"FileStorage:Type is \"{type}\", but FileStorage:{type}:").And.All.EndsWith(" is empty."));
    }

    [Test]
    public void A_wrong_form_is_reported_without_the_value()
    {
        var database = find("ConnectionStrings:InternalDbType=MsSql", "ConnectionStrings:InternalDb=Host=x;Password=hidden");
        Assert.That(database, Has.Count.EqualTo(1));
        Assert.That(database[0], Does.StartWith("ConnectionStrings:InternalDbType is \"MsSql\", but ConnectionStrings:InternalDb cannot be read: ")
            .And.Not.Contain("hidden"));
        var files = find("FileStorage:Type=AzureBlob", "FileStorage:AzureBlob:AccountName=a", "FileStorage:AzureBlob:ContainerName=c",
            "FileStorage:AzureBlob:AccountKey=hidden!");
        Assert.That(files, Has.Count.EqualTo(1));
        Assert.That(files[0], Does.StartWith("FileStorage:Type is \"AzureBlob\", but its settings cannot be used: ").And.Not.Contain("hidden"));
    }

    [TestCase("EmailSettings:SmtpHost")]
    [TestCase("ShopSettings:ReservationMinutes")]
    [TestCase("StripeSettings:SecretKey")]
    public void A_null_in_the_file_is_named(string setting)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection([new(setting, null)]).Build();
        Assert.That(SettingsCheck.FindProblems(configuration, "Production"),
            Is.EqualTo(new[] { $"{setting} is null. Write a value, or leave the setting out." }));
    }

    [Test]
    public void Every_wrong_form_is_reported_at_once() =>
        Assert.That(find("SecurityHeaders:Frame:Enabled=abc", "SecurityHeaders:ContentType:Enabled=abc", "EmailSettings:SmtpPort=abc"), Has.Count.EqualTo(3));

    [Test]
    public void The_shipped_file_has_the_form_that_an_update_writes()
    {
        // Otherwise every new installation rewrites it at its first start and keeps a backup.
        using var folder = new TempFolder();
        var shipped = File.ReadAllText(Path.Combine(TestFolders.Backend, "LetsShop/appsettings.json"));
        foreach (var name in new[] { "appsettings.json", "appsettings.template.json" })
            File.WriteAllText(folder.PathOf(name), shipped);
        WebApplication.CreateBuilder(new WebApplicationOptions { ContentRootPath = folder.Path }).Common().ConfigureAppSettingsPatch();
        Assert.That(File.ReadAllText(folder.PathOf("appsettings.json")), Is.EqualTo(shipped));
        Assert.That(Directory.GetFiles(folder.Path), Has.Length.EqualTo(2), "no backup");
    }

    [Test]
    public void Every_shipped_setting_and_section_has_a_comment_above_it()
    {
        var lines = shippedLines();
        var names = Enumerable.Range(0, lines.Length).Where(i => lines[i].StartsWith('"') && lines[i].Contains("\": ")).ToArray();
        Assert.That(names, Has.Length.GreaterThan(80));
        Assert.That(names.Where(i => !lines[i - 1].StartsWith("//", StringComparison.Ordinal)).Select(i => lines[i]), Is.Empty);
    }

    [TestCase("ShopSettings", typeof(ShopSettings))]
    [TestCase("StripeSettings", typeof(StripeSettings))]
    [TestCase("EmailSettings", typeof(EmailSettings))]
    [TestCase("FileStorage", typeof(FileStorageSettings))]
    [TestCase("SecurityHeaders", typeof(SecurityHeadersSettings))]
    public void Every_property_of_a_settings_class_is_in_the_file(string section, Type settings) => // the test above asks for the comment
        Assert.That(missing(shippedSettings().GetSection(section), settings), Is.Empty);

    [Test]
    public void No_secret_is_in_the_file()
    {
        string[] words = ["Secret", "Password", "Passphrase", "Key", "KeyId"];
        var secrets = shippedSettings().AsEnumerable().Where(s => s.Value != null && words.Any(w => s.Key.EndsWith(w, StringComparison.Ordinal))).ToArray();
        Assert.That(secrets, Has.Length.GreaterThan(10));
        Assert.That(secrets.Where(s => s.Value!.Length > 0).Select(s => s.Key), Is.Empty);
        Assert.That(shippedSettings()["ConnectionStrings:InternalDb"], Is.EqualTo("Data Source=database.db"), "a file has no login");
    }

    [TestCase("ConnectionStrings", "InternalDbType", typeof(InternalDbType))]
    [TestCase("FileStorage", "Type", typeof(FileStoreType))]
    [TestCase("EmailSettings", "Encryption", typeof(EmailEncryption))]
    [TestCase("Frame", "Value", typeof(FrameOptions))]
    [TestCase("MinimumLevel", "Default", typeof(LogEventLevel))]
    public void A_choice_lists_all_its_values_and_its_default(string section, string setting, Type values)
    {
        var lines = shippedLines();
        var start = Array.IndexOf(lines, $"\"{section}\": {{");
        var end = Array.FindIndex(lines, start, line => line.StartsWith($"\"{setting}\": ", StringComparison.Ordinal));
        var choices = lines[start..end].Where(line => line.StartsWith("// - ", StringComparison.Ordinal))
            .Select(line => line[5..].Split(':')[0]).TakeLast(Enum.GetNames(values).Length).ToArray();
        var shipped = lines[end].Split('"')[3];
        Assert.That(choices, Is.EquivalentTo(Enum.GetNames(values).Select(name => name == shipped ? $"{name} (default)" : name)));
    }

    private static IEnumerable<string> missing(IConfigurationSection section, Type settings)
    {
        foreach (var property in settings.GetProperties().Where(p => p.Name != nameof(ContentSecurityPolicySettings.GetValue))) // only for code
        {
            var child = section.GetSection(property.Name);
            if (!child.Exists())
                yield return child.Path;
            else if (property.PropertyType is { IsClass: true } type && type != typeof(string))
                foreach (var path in missing(child, type))
                    yield return path;
        }
    }

    private static IConfigurationRoot shippedSettings() =>
        new ConfigurationBuilder().AddJsonFile(Path.Combine(TestFolders.Backend, "LetsShop/appsettings.json")).Build();

    private static string[] shippedLines() =>
        [.. File.ReadAllLines(Path.Combine(TestFolders.Backend, "LetsShop/appsettings.json")).Select(line => line.Trim())];

    [TestCase("Postgres", "Host=x;Database=d")]
    [TestCase("MsSql", "Server=x;Database=d")]
    [TestCase("MySql", "Server=x;Database=d")]
    [TestCase("Sqlite", "Data Source=x.db")]
    public void A_connection_string_of_the_right_engine_is_fine(string type, string connection) =>
        Assert.That(find($"ConnectionStrings:InternalDbType={type}", $"ConnectionStrings:InternalDb={connection}"), Is.Empty);

    [Test]
    public void A_password_without_encryption_has_to_be_written_out() =>
        Assert.That(find("EmailSettings:SmtpHost=mail", "EmailSettings:FromEmail=a@example.com", "EmailSettings:SmtpUser=u", "EmailSettings:SmtpPassword=p",
            "EmailSettings:Encryption=None", "HttpSettings:PublicUrl=https://shop.example.com"), Is.Empty);

    [TestCase("Development", 0)]
    [TestCase("Demo", 1)]
    public void Only_a_developer_sends_mails_without_a_public_address(string environment, int problems) =>
        Assert.That(findIn(environment, "EmailSettings:SmtpHost=mail", "EmailSettings:FromEmail=a@example.com"), Has.Count.EqualTo(problems));

    [Test]
    public void Addresses_for_containers_are_fine() =>
        Assert.That(find("HttpSettings:Urls:0=http://+:8080", "HttpSettings:Urls:1=http://*:8081", "HttpSettings:Urls:2=https://[::1]:8443"), Is.Empty);

    private static IReadOnlyList<string> find(params string[] settings) => findIn("Production", settings);

    private static IReadOnlyList<string> findIn(string environment, params string[] settings) => SettingsCheck.FindProblems(new ConfigurationBuilder()
        .AddInMemoryCollection(settings.Select(s => s.Split('=', 2)).ToDictionary(s => s[0], s => (string?)s[1])).Build(), environment);
}
