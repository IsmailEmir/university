using DotAndGame.Server;

var port = args.Length > 0 && int.TryParse(args[0], out var parsedPort)
    ? parsedPort
    : 5000;

using var cancellation = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cancellation.Cancel();
};

var server = new TcpGameServer(port);
Console.WriteLine("DotAndGame TCP server");
Console.WriteLine($"Listening on 0.0.0.0:{port}");
Console.WriteLine("Press Ctrl+C to stop.");

try
{
    await server.RunAsync(cancellation.Token);
}
catch (OperationCanceledException)
{
    // Normal shutdown.
}
