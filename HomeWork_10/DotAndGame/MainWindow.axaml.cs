using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Avalonia.Media;
using Avalonia.Threading;
using DotAndGame.Controls;
using DotAndGame.Shared;

namespace DotAndGame;

public sealed partial class MainWindow : Window
{
    private readonly ObservableCollection<PlayerRow> _players = new();
    private readonly List<GamePoint> _points = new();
    private TcpGameClient? _client;

    public MainWindow()
    {
        InitializeComponent();

        PlayersList.ItemsSource = _players;
        PlayersList.ItemTemplate = new FuncDataTemplate<PlayerRow>((player, _) =>
        {
            var panel = new StackPanel
            {
                Orientation = Avalonia.Layout.Orientation.Horizontal,
                Spacing = 8,
                Margin = new Thickness(0, 4)
            };
            panel.Children.Add(new TextBlock
            {
                Text = "●",
                Foreground = player.Brush,
                FontSize = 18,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            });
            panel.Children.Add(new TextBlock
            {
                Text = player.Name,
                FontSize = 16,
                VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center
            });
            return panel;
        });

        GameField.PointPressed += OnGameFieldPointPressed;
        Closed += async (_, _) => await DisconnectAsync();
    }

    private async void ConnectButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameBox.Text))
        {
            SetStatus("Введите имя игрока.");
            return;
        }

        if (!int.TryParse(PortBox.Text, out var port) || port is < 1 or > 65535)
        {
            SetStatus("Некорректный порт.");
            return;
        }

        try
        {
            _client = new TcpGameClient();
            _client.MessageReceived += OnMessageReceived;
            _client.Disconnected += OnDisconnected;
            await _client.ConnectAsync(HostBox.Text ?? "127.0.0.1", port, NameBox.Text.Trim());

            ConnectButton.IsEnabled = false;
            DisconnectButton.IsEnabled = true;
            SetStatus("Подключено");
        }
        catch (Exception ex)
        {
            await DisconnectAsync();
            SetStatus($"Ошибка подключения: {ex.Message}");
        }
    }

    private async void DisconnectButton_OnClick(object? sender, Avalonia.Interactivity.RoutedEventArgs e) =>
        await DisconnectAsync();

    private async Task DisconnectAsync()
    {
        var client = _client;
        _client = null;

        if (client is not null)
        {
            client.MessageReceived -= OnMessageReceived;
            client.Disconnected -= OnDisconnected;
            await client.DisposeAsync();
        }

        if (!Dispatcher.UIThread.CheckAccess())
            return;

        ConnectButton.IsEnabled = true;
        DisconnectButton.IsEnabled = false;
        SetStatus("Не подключено");
    }

    private void OnGameFieldPointPressed(float x, float y)
    {
        if (_client is null)
            return;

        _ = _client.SendPointAsync(x, y);
    }

    private void OnMessageReceived(GameMessage message)
    {
        Dispatcher.UIThread.Post(() =>
        {
            switch (message.Type)
            {
                case "GameState":
                    _players.Clear();
                    foreach (var player in message.Players ?? [])
                        _players.Add(ToRow(player));

                    _points.Clear();
                    _points.AddRange(message.Points ?? []);
                    RefreshField();
                    break;

                case "Players":
                    _players.Clear();
                    foreach (var player in message.Players ?? [])
                        _players.Add(ToRow(player));
                    break;

                case "PointAdded":
                    var color = message.Color ?? _players
                        .FirstOrDefault(p => p.Id == message.PlayerId)?.Color ?? "#333333";

                    _points.Add(new GamePoint
                    {
                        X = message.X,
                        Y = message.Y,
                        PlayerId = message.PlayerId ?? string.Empty,
                        Color = color
                    });
                    RefreshField();
                    break;

                case "Error":
                    SetStatus(message.Error ?? "Ошибка сервера.");
                    break;
            }
        });
    }

    private void OnDisconnected()
    {
        Dispatcher.UIThread.Post(() =>
        {
            ConnectButton.IsEnabled = true;
            DisconnectButton.IsEnabled = false;
            SetStatus("Соединение закрыто");
        });
    }

    private void RefreshField()
    {
        GameField.SetPoints(_points.ToArray());
        PointCountText.Text = $"Точек: {_points.Count}";
    }

    private static PlayerRow ToRow(Player player) =>
        new(player.Id, player.Name, player.Color, Brush.Parse(player.Color));

    private void SetStatus(string text) => StatusText.Text = text;

    private sealed record PlayerRow(string Id, string Name, string Color, IBrush Brush);
}
