using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Trizbort.Avalonia.Drawing;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Region = Trizbort.Domain.Misc.Region;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;
using CoreRect = Trizbort.Domain.Misc.Rect;

namespace Trizbort.Avalonia.Controls;

/// <summary>The parts of the sample map that the theme designer lets you click and change.</summary>
public enum ThemeSampleElement
{
    None,
    Canvas,
    Room,
    RoomName,
    Subtitle,
    Objects,
    Join,
    JoinLabel,
    DarkCorner
}

/// <summary>
///   A small sample map drawn in a theme's look (canvas, grid, room shape, fills, borders, fonts, lines and arrows),
///   without applying the theme. <see cref="Compact" /> draws a thumbnail with no text. The theme designer uses it
///   large, clicks on its parts (<see cref="HitTest" />) and outlines the one chosen (<see cref="Selected" />).
///   Lee, 29 Nov 2026.
/// </summary>
public class MapThemePreview : Control
{
    public static readonly StyledProperty<MapTheme?> LookProperty =
        AvaloniaProperty.Register<MapThemePreview, MapTheme?>(nameof(Look));

    public static readonly StyledProperty<bool> CompactProperty =
        AvaloniaProperty.Register<MapThemePreview, bool>(nameof(Compact));

    public static readonly StyledProperty<ThemeSampleElement> SelectedProperty =
        AvaloniaProperty.Register<MapThemePreview, ThemeSampleElement>(nameof(Selected));

    // the sample, in map units; scaled to fit
    private const double SampleWidth = 340;
    private const double SampleHeight = 190;

    private readonly Dictionary<ThemeSampleElement, Rect> _bounds = new();

    static MapThemePreview()
    {
        AffectsRender<MapThemePreview>(LookProperty, CompactProperty, SelectedProperty);
    }

    public MapTheme? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    public bool Compact
    {
        get => GetValue(CompactProperty);
        set => SetValue(CompactProperty, value);
    }

    /// <summary>The part outlined as chosen.</summary>
    public ThemeSampleElement Selected
    {
        get => GetValue(SelectedProperty);
        set => SetValue(SelectedProperty, value);
    }

    /// <summary>Raised after each drawing, when <see cref="BoundsOf" /> is up to date.</summary>
    public event EventHandler? Drawn;

    /// <summary>The map units shown per screen pixel's worth of the sample: how far a drag of one pixel moves things.</summary>
    public double Scale { get; private set; } = 1;

    /// <summary>Where a part was drawn, in this control's coordinates, as of the last render.</summary>
    public Rect BoundsOf(ThemeSampleElement element)
    {
        return _bounds.TryGetValue(element, out var rect) ? rect : default;
    }

    /// <summary>The part under a point: text first, then the dark corner, the join, a room, else the canvas.</summary>
    public ThemeSampleElement HitTest(Point point)
    {
        foreach (var element in new[]
                 {
                     ThemeSampleElement.RoomName, ThemeSampleElement.Subtitle, ThemeSampleElement.JoinLabel,
                     ThemeSampleElement.Objects, ThemeSampleElement.DarkCorner, ThemeSampleElement.Join, ThemeSampleElement.Room
                 })
            if (_bounds.TryGetValue(element, out var rect) && rect.Contains(point))
                return element;
        return new Rect(Bounds.Size).Contains(point) ? ThemeSampleElement.Canvas : ThemeSampleElement.None;
    }

    public override void Render(DrawingContext context)
    {
        _bounds.Clear();
        if (Look is not { } theme || Bounds.Width < 2 || Bounds.Height < 2) return;
        CoreColor Named(string name, CoreColor fallback) => SafeColor(() => theme.ColorOf(name, fallback), fallback);

        var canvas = Named("canvas", CoreColor.White);
        context.DrawRectangle(canvas.ToBrush(), null, new Rect(Bounds.Size));

        var scale = Math.Min(Bounds.Width / SampleWidth, Bounds.Height / SampleHeight);
        Scale = scale;
        var offset = new Vector((Bounds.Width - SampleWidth * scale) / 2, (Bounds.Height - SampleHeight * scale) / 2);
        Rect ToControl(Rect r) => new(r.X * scale + offset.X, r.Y * scale + offset.Y, r.Width * scale, r.Height * scale);

        if (theme.GridVisible && theme.GridSize > 0)
        {
            var step = theme.GridSize * scale * 0.5;
            if (step >= 4)
            {
                var gridPen = new Pen(Named("grid", CoreColor.LightGray).ToBrush(), 1);
                for (var x = offset.X % step; x < Bounds.Width; x += step)
                    context.DrawLine(gridPen, new Point(Math.Round(x) + 0.5, 0), new Point(Math.Round(x) + 0.5, Bounds.Height));
                for (var gy = offset.Y % step; gy < Bounds.Height; gy += step)
                    context.DrawLine(gridPen, new Point(0, Math.Round(gy) + 0.5), new Point(Bounds.Width, Math.Round(gy) + 0.5));
            }
        }

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offset)))
        {
            var border = Named("border", CoreColor.MidnightBlue);
            var line = Named("line", border);
            var (fill, roomText) = SafeRegion(theme);
            var lineWidth = Math.Clamp(theme.LineWidth, 0.5, 8) * (Compact ? 1.6 : 1);

            var left = new CoreRect(20, 40, 120, 68);
            var right = new CoreRect(200, 40, 120, 68);

            // a join with its arrow and direction label
            var linePen = new Pen(line.ToBrush(), lineWidth);
            var arrow = Math.Clamp(theme.ArrowSize, 4, 30);
            var y = left.Y + left.Height / 2;
            var tip = new Point(right.X, y);
            context.DrawLine(linePen, new Point(left.Right, y), new Point(tip.X - arrow * 0.8, y));
            var head = new StreamGeometry();
            using (var g = head.Open())
            {
                g.BeginFigure(tip, true);
                g.LineTo(new Point(tip.X - arrow, y - arrow / 2));
                g.LineTo(new Point(tip.X - arrow, y + arrow / 2));
                g.EndFigure(true);
            }

            context.DrawGeometry(line.ToBrush(), null, head);
            _bounds[ThemeSampleElement.Join] = ToControl(new Rect(left.Right, y - Math.Max(arrow, 8) / 2, right.X - left.Right, Math.Max(arrow, 8)));

            DrawRoom(context, theme, left, fill, border, lineWidth, false, 3);
            var corner = DrawRoom(context, theme, right, fill, border, lineWidth, true, 5);
            _bounds[ThemeSampleElement.Room] = ToControl(new Rect(left.X, left.Y, left.Width, left.Height));
            _bounds[ThemeSampleElement.DarkCorner] = ToControl(corner);

            if (!Compact)
            {
                _bounds[ThemeSampleElement.RoomName] = ToControl(DrawText(context, "Lighthouse", theme.RoomFont, roomText, left, 0.38));
                _bounds[ThemeSampleElement.Subtitle] =
                    ToControl(DrawText(context, "top of the stairs", theme.SubtitleFont, Named("subTitle", roomText), left, 0.72));
                DrawText(context, "Cellar", theme.RoomFont, roomText, right, 0.5);
                _bounds[ThemeSampleElement.JoinLabel] = ToControl(DrawText(context, "east", theme.LineFont, Named("lineText", line),
                    new CoreRect(left.Right, (float)(y - theme.TextOffset - theme.LineFont.Size * 1.6), right.X - left.Right, 14), 0.5));
                var objects = Format("lamp\nbrass key", theme.ObjectFont, Named("smallText", border));
                var at = new Point(left.X + 2, left.Bottom + Math.Clamp(theme.ObjectListOffset, 0, 60) + 2);
                context.DrawText(objects, at);
                _bounds[ThemeSampleElement.Objects] = ToControl(new Rect(at, new Size(objects.Width, objects.Height)));
            }
        }

        if (Selected != ThemeSampleElement.None && _bounds.TryGetValue(Selected, out var chosen))
        {
            var ring = new Pen(new SolidColorBrush(Color.FromRgb(0x2f, 0x5b, 0xd3)), 2, new DashStyle(new double[] { 3, 2 }, 0));
            context.DrawRectangle(null, ring, chosen.Inflate(5));
        }

        Drawn?.Invoke(this, EventArgs.Empty);
    }

    private static Rect DrawRoom(DrawingContext context, MapTheme theme, CoreRect bounds, CoreColor fill, CoreColor border,
        double lineWidth, bool dark, int seed)
    {
        var geometry = theme.DefaultRoomShape switch
        {
            RoomShape.RoundedCorners => DrawingAdapters.CreateRoundedRectangleGeometry(bounds, new CornerRadii(), theme.HandDrawn, seed),
            RoomShape.Ellipse => DrawingAdapters.CreateEllipseGeometry(bounds, theme.HandDrawn, seed),
            RoomShape.Octagonal => DrawingAdapters.CreateOctagonalGeometry(bounds, new CornerRadii(), theme.HandDrawn, seed),
            _ => DrawingAdapters.CreateSquareGeometry(bounds, theme.HandDrawn, seed)
        };
        context.DrawGeometry(fill.ToBrush(), null, geometry);
        var size = Math.Clamp(theme.DarknessStripeSize, 6, bounds.Height / 2);
        if (dark)
        {
            // a dark room's shaded corner
            var corner = new StreamGeometry();
            using (var g = corner.Open())
            {
                g.BeginFigure(new Point(bounds.Right - size, bounds.Y), true);
                g.LineTo(new Point(bounds.Right, bounds.Y));
                g.LineTo(new Point(bounds.Right, bounds.Y + size));
                g.EndFigure(true);
            }

            using (context.PushGeometryClip(geometry)) context.DrawGeometry(border.ToBrush(), null, corner);
        }

        context.DrawGeometry(null, new Pen(border.ToBrush(), lineWidth), geometry);
        return new Rect(bounds.Right - size, bounds.Y, size, size);
    }

    private static Rect DrawText(DrawingContext context, string text, ThemeFont font, CoreColor color, CoreRect bounds, double down)
    {
        var formatted = Format(text, font, color);
        formatted.TextAlignment = TextAlignment.Center;
        formatted.MaxTextWidth = Math.Max(1, bounds.Width - 6);
        var top = bounds.Y + (bounds.Height - formatted.Height) * down;
        context.DrawText(formatted, new Point(bounds.X + 3, top));
        var width = Math.Min(formatted.WidthIncludingTrailingWhitespace, formatted.MaxTextWidth);
        return new Rect(bounds.X + 3 + (formatted.MaxTextWidth - width) / 2, top, width, formatted.Height);
    }

    private static FormattedText Format(string text, ThemeFont font, CoreColor color)
    {
        return new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, font.ToTypeface(),
            Math.Clamp(font.Size, 4, 40), color.ToBrush());
    }

    private static (CoreColor Fill, CoreColor Text) SafeRegion(MapTheme theme)
    {
        try
        {
            return theme.RegionColors(Region.DefaultRegion);
        }
        catch (Exception)
        {
            return (CoreColor.White, CoreColor.MidnightBlue);
        }
    }

    private static CoreColor SafeColor(Func<CoreColor> read, CoreColor fallback)
    {
        try
        {
            return read();
        }
        catch (Exception)
        {
            return fallback;
        }
    }
}
