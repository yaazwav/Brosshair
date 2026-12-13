using System.Collections.Concurrent;
using System.Windows;
using System.Windows.Media;
using Brosshair.Core.Models;
using Brosshair.Core.Rendering;

namespace Brosshair.Overlay;

/// <summary>
/// Renders a crosshair from <see cref="CrosshairGeometryBuilder"/>. This exact visual is used by
/// the editor preview and by the desktop overlay, so both are guaranteed to look identical.
/// </summary>
public sealed class CrosshairView : FrameworkElement
{
    private static readonly ConcurrentDictionary<RgbColor, SolidColorBrush> BrushCache = new();

    public static readonly DependencyProperty CrosshairStyleProperty = DependencyProperty.Register(
        nameof(CrosshairStyle),
        typeof(CrosshairStyle),
        typeof(CrosshairView),
        new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty DpiScaleProperty = DependencyProperty.Register(
        nameof(DpiScale),
        typeof(double),
        typeof(CrosshairView),
        new FrameworkPropertyMetadata(1.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty RenderOriginXProperty = DependencyProperty.Register(
        nameof(RenderOriginX),
        typeof(double),
        typeof(CrosshairView),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty RenderOriginYProperty = DependencyProperty.Register(
        nameof(RenderOriginY),
        typeof(double),
        typeof(CrosshairView),
        new FrameworkPropertyMetadata(double.NaN, FrameworkPropertyMetadataOptions.AffectsRender));

    public CrosshairStyle? CrosshairStyle
    {
        get => (CrosshairStyle?)GetValue(CrosshairStyleProperty);
        set => SetValue(CrosshairStyleProperty, value);
    }

    /// <summary>Physical pixels per device-independent pixel. Set to the monitor scale for the overlay.</summary>
    public double DpiScale
    {
        get => (double)GetValue(DpiScaleProperty);
        set => SetValue(DpiScaleProperty, value);
    }

    /// <summary>
    /// Physical-pixel position of the crosshair origin inside the compact overlay window.
    /// When unset (NaN), the crosshair is centered inside the view, which is what previews want.
    /// </summary>
    public double RenderOriginX
    {
        get => (double)GetValue(RenderOriginXProperty);
        set => SetValue(RenderOriginXProperty, value);
    }

    public double RenderOriginY
    {
        get => (double)GetValue(RenderOriginYProperty);
        set => SetValue(RenderOriginYProperty, value);
    }

    public CrosshairView()
    {
        IsHitTestVisible = false;
        RenderOptions.SetEdgeMode(this, EdgeMode.Unspecified);
        SnapsToDevicePixels = false;
    }

    protected override void OnRender(DrawingContext drawingContext)
    {
        base.OnRender(drawingContext);
        var style = CrosshairStyle;
        if (style is null || !style.HasVisibleGeometry) return;

        var primitives = CrosshairGeometryBuilder.Build(style);
        if (primitives.Count == 0) return;

        var dpi = DpiScale;
        if (!double.IsFinite(dpi) || dpi <= 0) dpi = 1;

        var centerX = RenderOriginX;
        var centerY = RenderOriginY;
        if (!double.IsFinite(centerX)) centerX = ActualWidth / 2.0 * dpi;
        if (!double.IsFinite(centerY)) centerY = ActualHeight / 2.0 * dpi;

        var fill = GetBrush(style.Color, style.Opacity);
        var outline = GetBrush(style.OutlineColor, style.Opacity);

        drawingContext.PushTransform(new ScaleTransform(1.0 / dpi, 1.0 / dpi));
        drawingContext.PushTransform(new TranslateTransform(centerX, centerY));

        foreach (var primitive in primitives)
        {
            var brush = primitive.IsOutline ? outline : fill;
            var pen = primitive.IsStroke
                ? new Pen(brush, primitive.StrokeThickness)
                : null;

            drawingContext.PushTransform(new RotateTransform(primitive.RotationDegrees, primitive.CenterX, primitive.CenterY));
            if (primitive.Kind == CrosshairPrimitiveKind.Ellipse)
            {
                drawingContext.DrawEllipse(
                    primitive.IsStroke ? null : brush,
                    pen,
                    new Point(primitive.CenterX, primitive.CenterY),
                    primitive.Width / 2.0,
                    primitive.Height / 2.0);
            }
            else
            {
                var rect = new Rect(
                    primitive.CenterX - primitive.Width / 2.0,
                    primitive.CenterY - primitive.Height / 2.0,
                    primitive.Width,
                    primitive.Height);
                drawingContext.DrawRectangle(primitive.IsStroke ? null : brush, pen, rect);
            }
            drawingContext.Pop();
        }

        drawingContext.Pop();
        drawingContext.Pop();
    }

    private static SolidColorBrush GetBrush(RgbColor color, double opacity)
    {
        var baseBrush = BrushCache.GetOrAdd(color, c =>
        {
            var brush = new SolidColorBrush(Color.FromRgb(c.R, c.G, c.B));
            brush.Freeze();
            return brush;
        });
        if (Math.Abs(opacity - 1) < 0.001) return baseBrush;
        var translucent = new SolidColorBrush(baseBrush.Color) { Opacity = Math.Clamp(opacity, 0, 1) };
        translucent.Freeze();
        return translucent;
    }
}
