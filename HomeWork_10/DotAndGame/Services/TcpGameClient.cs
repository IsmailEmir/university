using System.Net.Sockets;
using System.Text;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame;

/// <summary>
/// Owns the TCP connection and exposes server messages as .NET events.
/// All UI updates are dispatched by MainWindow onto Avalonia's UI thread.
/// </summary>
public sealed class TcpGameClient : IAsyncDisposable
{
    private readonly SemaphoreSlim _writeLock = new(1, 1);
    private readonly CancellationTokenSource _cancellation = new();
    private TcpClient? _tcpClient;
    private StreamReader? _reader;
    private StreamWriter? _writer;
    private Task? _receiveTask;

    public event Action<GameMessage>? MessageReceived;
    public event Action? Disconnected;

    public async Task ConnectAsync(string host, int port, string playerName)
    {
        _tcpClient = new TcpClient { NoDelay = true };
        await _tcpClient.ConnectAsync(host, port, _cancellation.Token);

        var stream = _tcpClient.GetStream();
        _reader = new StreamReader(stream, Encoding.UTF8, false, leaveOpen: true);
        _writer = new StreamWriter(stream, new UTF8Encoding(false), leaveOpen: true)
        {
            AutoFlush = true
        };

        await SendAsync(new GameMessage { Type = "Join", Name = playerName });
        _receiveTask = ReceiveLoopAsync(_cancellation.Token);
    }

    public Task SendPointAsync(float x, float y) =>
        SendAsync(new GameMessage { Type = "PlacePoint", X = x, Y = y });

    private async Task SendAsync(GameMessage message)
    {
        if (_writer is null)
            return;

        await _writeLock.WaitAsync(_cancellation.Token);
        try
        {
            var json = JsonSerializer.Serialize(message);
            await _writer.WriteLineAsync(json);
        }
        finally
        {
            _writeLock.Release();
        }
    }

    private async Task ReceiveLoopAsync(CancellationToken cancellationToken)
    {
        try
        {
            while (!cancellationToken.IsCancellationRequested && _reader is not null)
            {
                var line = await _reader.ReadLineAsync(cancellationToken);
                if (line is null)
                    break;

                var message = JsonSerializer.Deserialize<GameMessage>(line);
                if (message is not null)
                    MessageReceived?.Invoke(message);
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested) { }
        catch (IOException) { }
        catch (SocketException) { }
        finally
        {
            Disconnected?.Invoke();
        }
    }

    public async ValueTask DisposeAsync()
    {
        _cancellation.Cancel();
        _tcpClient?.Close();

        if (_receiveTask is not null)
        {
            try { await _receiveTask; }
            catch (OperationCanceledException) { }
        }

        _reader?.Dispose();
        _writer?.Dispose();
        _tcpClient?.Dispose();
        _writeLock.Dispose();
        _cancellation.Dispose();
    }
}
