namespace DotAndGame.Shared;

/// <summary>
/// A line-delimited JSON protocol message shared by the client and server.
/// </summary>
public sealed class GameMessage
{
    public string Type { get; set; } = string.Empty;
    public string? Name { get; set; }
    public string? PlayerId { get; set; }
    public string? Color { get; set; }
    public float X { get; set; }
    public float Y { get; set; }
    public List<Player>? Players { get; set; }
    public List<GamePoint>? Points { get; set; }
    public string? Error { get; set; }
}
