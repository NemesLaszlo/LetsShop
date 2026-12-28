using System.Net;
using System.Net.Sockets;

namespace LetsShop.Tests.Infrastructure;

/// <summary>A mail server that takes everything and keeps what it was told. It knows just enough SMTP for one sender after the other.</summary>
public sealed class SmtpStandIn : IDisposable
{
    private readonly TcpListener _listener = new(IPAddress.Loopback, 0);
    private readonly List<string> _commands = [];
    private readonly List<string> _mails = [];

    public SmtpStandIn()
    {
        _listener.Start();
        _ = serveAsync();
    }

    public int Port => ((IPEndPoint)_listener.LocalEndpoint).Port;

    /// <summary>The commands, without the mails themselves.</summary>
    public IReadOnlyList<string> Commands => copyOf(_commands);

    /// <summary>The mails as they went over the wire.</summary>
    public IReadOnlyList<string> Mails => copyOf(_mails);

    public bool RefuseRecipients { get; set; }

    public void Dispose() => _listener.Dispose();

    private async Task serveAsync()
    {
        while (true)
        {
            var client = await _listener.AcceptTcpClientAsync();
            _ = talkAsync(client);
        }
    }

    private async Task talkAsync(TcpClient client)
    {
        using var connection = client;
        await using var stream = client.GetStream();
        using var reader = new StreamReader(stream);
        await using var writer = new StreamWriter(stream) { AutoFlush = true, NewLine = "\r\n" };
        await writer.WriteLineAsync("220 stand-in");
        while (await reader.ReadLineAsync() is { } line)
        {
            add(_commands, line);
            if (line == "DATA")
            {
                await writer.WriteLineAsync("354 go on");
                var mail = new List<string>();
                while (await reader.ReadLineAsync() is { } text && text != ".")
                    mail.Add(text);
                add(_mails, string.Join('\n', mail));
            }
            await writer.WriteLineAsync(line.Split(' ')[0] switch
            {
                // It takes a password and offers no encryption.
                "EHLO" => "250-stand-in\r\n250 AUTH PLAIN",
                "AUTH" => "235 welcome",
                // As real servers do, with the address in the answer.
                "RCPT" when RefuseRecipients => $"550 {line[8..]} is unknown",
                _ => "250 fine"
            });
        }
    }

    private static void add(List<string> list, string text)
    {
        lock (list)
            list.Add(text);
    }

    private static List<string> copyOf(List<string> list)
    {
        lock (list)
            return [.. list];
    }
}
