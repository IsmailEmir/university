using DotAndGame.Shared;

namespace DotAndGame.Server;

/// <summary>
/// Stores game data independently from TCP connections.
/// The server serializes calls to this class with its own gate so that
/// state changes and outbound queue writes preserve the same order.
/// </summary>
public sealed class GameState
{
    private static readonly string[] Palette =
    [
        "#E74C3C", "#3498DB", "#2ECC71",
        "#9B59B6", "#F39C12", "#1ABC9C"
    ];

    private readonly object _sync = new();
    private readonly Dictionary<string, Player> _players = new();
    private readonly List<GamePoint> _points = [];

    public Player AddPlayer(string id, string name)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(id);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        lock (_sync)
        {
            if (_players.ContainsKey(id))
                throw new InvalidOperationException("Player is already registered.");

            var usedColors = _players.Values
                .Select(p => p.Color)
                .ToHashSet(StringComparer.OrdinalIgnoreCase);

            var color = Palette.FirstOrDefault(c => !usedColors.Contains(c));
            if (color is null)
                throw new InvalidOperationException("All player colors are currently in use.");

            var player = new Player { Id = id, Name = name.Trim(), Color = color };
            _players.Add(id, player);
            return Clone(player);
        }
    }

    public GamePoint? AddPoint(string playerId, float x, float y)
    {
        if (!float.IsFinite(x) || !float.IsFinite(y) || x is < 0 or > 1 || y is < 0 or > 1)
            return null;

        lock (_sync)
        {
            if (!_players.TryGetValue(playerId, out var player))
                return null;

            var point = new GamePoint
            {
                X = x,
                Y = y,
                PlayerId = player.Id,
                Color = player.Color
            };
            _points.Add(point);
            return Clone(point);
        }
    }

    /// <summary>
    /// Removes only the active player. Their points remain until the final
    /// active player disconnects, at which point the whole session is reset.
    /// </summary>
    public bool RemovePlayer(string playerId)
    {
        lock (_sync)
        {
            _players.Remove(playerId);

            if (_players.Count != 0)
                return false;

            _points.Clear();
            return true;
        }
    }

    public GameMessage CreateSnapshot()
    {
        lock (_sync)
        {
            return new GameMessage
            {
                Type = "GameState",
                Players = _players.Values.Select(Clone).ToList(),
                Points = _points.Select(Clone).ToList()
            };
        }
    }

    public GameMessage CreatePlayersMessage()
    {
        lock (_sync)
        {
            return new GameMessage
            {
                Type = "Players",
                Players = _players.Values.Select(Clone).ToList()
            };
        }
    }

    public int PlayerCount
    {
        get { lock (_sync) return _players.Count; }
    }

    public int PointCount
    {
        get { lock (_sync) return _points.Count; }
    }

    private static Player Clone(Player p) =>
        new() { Id = p.Id, Name = p.Name, Color = p.Color };

    private static GamePoint Clone(GamePoint p) =>
        new() { X = p.X, Y = p.Y, PlayerId = p.PlayerId, Color = p.Color };
}
