using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using System.Threading.Channels;
using DotAndGame.Shared;

namespace DotAndGame.Server;

internal sealed class ClientConnection(TcpClient tcpClient)
{
    public TcpClient TcpClient { get; } = tcpClient;
    public string? PlayerId { get; set; }

    public Channel<GameMessage> Outgoing { get; } =
        Channel.CreateUnbounded<GameMessage>(new UnboundedChannelOptions
        {
            SingleReader = true,
            SingleWriter = false
        });

    public async Task SendLoopAsync(CancellationToken cancellationToken)
    {
        await using var stream = TcpClient.GetStream();
        using var writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true)
        {
            AutoFlush = true
        };

        await foreach (var message in Outgoing.Reader.ReadAllAsync(cancellationToken))
        {
            var json = JsonSerializer.Serialize(message);
            await writer.WriteLineAsync(json);
        }
    }

    public void Enqueue(GameMessage message) => Outgoing.Writer.TryWrite(message);
}
