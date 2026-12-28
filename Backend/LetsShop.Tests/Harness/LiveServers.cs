using LetsShop.Common.Settings;

namespace LetsShop.Tests.Harness;

/// <summary>The servers of <c>Live/compose.yaml</c>, which only run when somebody started them.</summary>
public static class LiveServers
{
    /// <summary>Knows the form of every request to Stripe and answers with invented objects. It remembers nothing.</summary>
    public const string StripeMock = "http://127.0.0.1:32111";

    public static (string, string)[] Redis { get; } =
        [("CacheSettings:Type", "Redis"), ("CacheSettings:RedisCacheSettings:Configuration", "127.0.0.1:32379")];

    /// <summary>Leaves the test out unless somebody asked for those that need these servers.</summary>
    public static void Need()
    {
        if (Environment.GetEnvironmentVariable("LETSSHOP_LIVE_TESTS") != "1")
            Assert.Ignore("Set LETSSHOP_LIVE_TESTS=1 to run the tests that need real servers.");
    }

    public static (string, string)[] Minio(string bucket, string folder = "", string secretKey = "LetsShop_1") =>
    [
        ("FileStorage:Type", "Minio"), ("FileStorage:Minio:HostAndPort", "127.0.0.1:32900"), ("FileStorage:Minio:UseSSL", "false"),
        ("FileStorage:Minio:AccessKey", "letsshop"), ("FileStorage:Minio:SecretKey", secretKey), ("FileStorage:Minio:BucketName", bucket),
        ("FileStorage:Minio:RootPath", folder)
    ];

    public static string ConnectionTo(InternalDbType type, string database) => type switch
    {
        InternalDbType.Postgres => $"Host=127.0.0.1;Port=32432;Username=postgres;Password=LetsShop_1;Database={database}",
        InternalDbType.MsSql => $"Server=127.0.0.1,32433;User Id=sa;Password=LetsShop_1;TrustServerCertificate=true;Database={database}",
        InternalDbType.MySql => $"Server=127.0.0.1;Port=32306;User ID=root;Password=LetsShop_1;Database={database}",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, null)
    };
}
