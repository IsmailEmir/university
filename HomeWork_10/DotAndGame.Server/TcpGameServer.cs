using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using DotAndGame.Shared;

namespace DotAndGame.Server;

public sealed class TcpGameServer
{
    private readonly TcpListener _listener;
    private readonly GameState _state = new();
    private readonly object _gate = new();
    private readonly Dictionary<string, ClientConnection> _clients = new();

    public TcpGameServer(int port)
    {
        _listener = new TcpListener(IPAddress.Any, port);
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _listener.Start();

        try
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var tcpClient = await _listener.AcceptTcpClientAsync(cancellationToken);
                tcpClient.NoDelay = true;
                var connection = new ClientConnection(tcpClient);
                _ = HandleClientAsync(connection, cancellationToken);
            }
        }
        finally
        {
            _listener.Stop();
            lock (_gate)
            {
                foreach (var client in _clients.Values)
                    client.Outgoing.Writer.TryComplete();
                _clients.Clear();
            }
        }
    }

    private async Task HandleClientAsync(
        ClientConnection connection,
        CancellationToken serverToken)
    {
        using var linked = CancellationTokenSource.CreateLinkedTokenSource(serverToken);
        var sendTask = connection.SendLoopAsync(linked.Token);

        try
        {
            using var reader = new StreamReader(
                connection.TcpClient.GetStream(),
                System.Text.Encoding.UTF8,
                detectEncodingFromByteOrderMarks: false,
                leaveOpen: true);

            while (!linked.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(linked.Token);
                if (line is null)
                    break;

                GameMessage? message;
                try
                {
                    message = JsonSerializer.Deserialize<GameMessage>(line);
                }
                catch (JsonException)
                {
                    connection.Enqueue(new GameMessage
                    {
                        Type = "Error",
                        Error = "Invalid JSON message."
                    });
                    continue;
                }

                if (message is null)
                    continue;

                if (connection.PlayerId is null)
                {
                    if (!string.Equals(message.Type, "Join", StringComparison.Ordinal))
                    {
                        connection.Enqueue(new GameMessage
                        {
                            Type = "Error",
                            Error = "The first message must be Join."
                        });
                        break;
                    }

                    RegisterClient(connection, message.Name);
                    continue;
                }

                if (message.Type == "PlacePoint")
                    HandlePlacePoint(connection, message);
            }
        }
        catch (OperationCanceledException) when (linked.IsCancellationRequested) { }
        catch (IOException) { }
        catch (SocketException) { }
        finally
        {
            DisconnectClient(connection);
            connection.Outgoing.Writer.TryComplete();
            linked.Cancel();

            try { await sendTask; }
            catch (OperationCanceledException) { }
            catch (IOException) { }

            connection.TcpClient.Dispose();
        }
    }

    private void RegisterClient(ClientConnection connection, string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            connection.Enqueue(new GameMessage { Type = "Error", Error = "Player name is required." });
            return;
        }

        lock (_gate)
        {
            var id = Guid.NewGuid().ToString("N");
            try
            {
                var player = _state.AddPlayer(id, name);
                connection.PlayerId = player.Id;
                _clients.Add(player.Id, connection);

                // The joining client gets one atomic snapshot containing itself.
                connection.Enqueue(_state.CreateSnapshot());

                // Existing clients receive the updated active-player list.
                var playersMessage = _state.CreatePlayersMessage();
                foreach (var client in _clients.Values)
                {
                    if (!ReferenceEquals(client, connection))
                        client.Enqueue(playersMessage);
                }

                Console.WriteLine($"{player.Name} joined ({player.Id}). Players: {_state.PlayerCount}");
            }
            catch (InvalidOperationException ex)
            {
                connection.Enqueue(new GameMessage { Type = "Error", Error = ex.Message });
            }
        }
    }

    private void HandlePlacePoint(ClientConnection connection, GameMessage message)
    {
        lock (_gate)
        {
            if (connection.PlayerId is null)
                return;

            var point = _state.AddPoint(connection.PlayerId, message.X, message.Y);
            if (point is null)
                return;

            var update = new GameMessage
            {
                Type = "PointAdded",
                PlayerId = point.PlayerId,
                X = point.X,
                Y = point.Y
            };

            // Color is authoritative and remains available after owner disconnects.
            update.Color = point.Color;

            foreach (var client in _clients.Values)
                client.Enqueue(update);
        }
    }

    private void DisconnectClient(ClientConnection connection)
    {
        lock (_gate)
        {
            if (connection.PlayerId is null ||
                !_clients.Remove(connection.PlayerId))
                return;

            var playerId = connection.PlayerId;
            var reset = _state.RemovePlayer(playerId);
            if (!reset)
            {
                var update = _state.CreatePlayersMessage();
                foreach (var client in _clients.Values)
                    client.Enqueue(update);
            }

            Console.WriteLine($"Player {playerId} disconnected. Players: {_state.PlayerCount}");
        }
    }
}
