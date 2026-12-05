using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using DotAndGame.Shared;

namespace DotAndGame.Controls;

/// <summary>
/// A lightweight custom Avalonia control that draws the board and its points.
/// Coordinates are normalized, so the same game state fits every window size.
/// </summary>
public sealed class GameFieldControl : Control
{
    private IReadOnlyList<GamePoint> _points = Array.Empty<GamePoint>();

    public event Action<float, float>? PointPressed;

    public void SetPoints(IReadOnlyList<GamePoint> points)
    {
        _points = points;
        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        var bounds = Bounds;
        context.FillRectangle(Brushes.White, bounds);

        // A subtle frame makes the playable area visible.
        context.DrawRectangle(null, new Pen(Brushes.LightGray, 1), bounds);

        foreach (var point in _points)
        {
            var x = point.X * bounds.Width;
            var y = point.Y * bounds.Height;
            var brush = Brush.Parse(point.Color);
            const double radius = 5;

            context.DrawEllipse(brush, new Pen(Brushes.White, 1), new Point(x, y), radius, radius);
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);

        var position = e.GetPosition(this);
        if (Bounds.Width <= 0 || Bounds.Height <= 0)
            return;

        var x = (float)(position.X / Bounds.Width);
        var y = (float)(position.Y / Bounds.Height);

        if (x is >= 0 and <= 1 && y is >= 0 and <= 1)
            PointPressed?.Invoke(x, y);

        e.Handled = true;
    }
}
