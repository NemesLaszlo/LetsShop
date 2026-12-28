using LetsShop.Common.Authorization;
using LetsShop.Common.Settings;
using LetsShop.Tests.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace LetsShop.Tests.Harness;

/// <summary>
/// A whole shop on one engine: a database, a folder for files, and as many servers as a test starts. The servers are real ones with addresses of
/// their own, so two of them do what two computers do.
/// </summary>
public sealed class TestShop(InternalDbType type, params (string Name, string Value)[] settings) : IAsyncDisposable
{
    private readonly TempFolder _data = new();
    private readonly List<TestApp> _servers = [];

    public TestEngineDatabase Database { get; } = new(type);

    public TestCrashPoints CrashPoints { get; } = new();

    /// <summary><c>Demo</c> and <c>Development</c> also allow the simulated payment and the demo data.</summary>
    public string Environment { get; init; } = "Production";

    /// <summary>The place for stand-ins: <c>services => services.AddSingleton&lt;IShopAuditService>(audit)</c>.</summary>
    public Action<IServiceCollection> AddServices { get; init; } = _ => { };

    /// <summary>Starts a server. The next one shares its database and its folder.</summary>
    public TestApp StartServer()
    {
        var server = new TestApp(_data.Path, [.. Database.Settings, ("HttpSettings:Urls:0", "http://127.0.0.1:0"), .. settings])
        {
            Environment = Environment,
            AddServices = services =>
            {
                TestLogin.Add(services);
                CrashPoints.Add(services);
                AddServices(services);
            }
        };
        _servers.Add(server);
        server.UseKestrel();
        server.StartServer();
        return server;
    }

    /// <summary>A browser in which somebody is signed in.</summary>
    public static HttpClient SignIn(TestApp server, Guid accountId, params Permission[] permissions) =>
        TestLogin.SignIn(server.CreateClient(), accountId, permissions);

    public async ValueTask DisposeAsync()
    {
        CrashPoints.Dispose(); // first: a server waits for its requests, also for one that hangs at a crash point
        foreach (var server in _servers)
            await server.DisposeAsync();
        await Database.DisposeAsync();
        _data.Dispose();
    }
}
