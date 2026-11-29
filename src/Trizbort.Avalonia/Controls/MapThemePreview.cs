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

/// <summary>
///   A small sample map drawn in a theme's look (canvas, grid, room shape, fills, borders, fonts, lines and arrows),
///   without applying the theme. <see cref="Compact" /> draws a thumbnail with no text. Lee, 29 Nov 2026.
/// </summary>
public sealed class MapThemePreview : Control
{
    public static readonly StyledProperty<MapTheme?> ThemeProperty =
        AvaloniaProperty.Register<MapThemePreview, MapTheme?>(nameof(Theme));

    public static readonly StyledProperty<bool> CompactProperty =
        AvaloniaProperty.Register<MapThemePreview, bool>(nameof(Compact));

    // the sample, in map units; scaled to fit
    private const double SampleWidth = 340;
    private const double SampleHeight = 190;

    static MapThemePreview()
    {
        AffectsRender<MapThemePreview>(ThemeProperty, CompactProperty);
    }

    public MapTheme? Theme
    {
        get => GetValue(ThemeProperty);
        set => SetValue(ThemeProperty, value);
    }

    public bool Compact
    {
        get => GetValue(CompactProperty);
        set => SetValue(CompactProperty, value);
    }

    public override void Render(DrawingContext context)
    {
        if (Theme is not { } theme || Bounds.Width < 2 || Bounds.Height < 2) return;
        CoreColor Named(string name, CoreColor fallback) => SafeColor(() => theme.ColorOf(name, fallback), fallback);

        var canvas = Named("canvas", CoreColor.White);
        context.DrawRectangle(canvas.ToBrush(), null, new Rect(Bounds.Size));

        var scale = Math.Min(Bounds.Width / SampleWidth, Bounds.Height / SampleHeight);
        var offset = new Vector((Bounds.Width - SampleWidth * scale) / 2, (Bounds.Height - SampleHeight * scale) / 2);

        if (theme.GridVisible && theme.GridSize > 0)
        {
            var step = theme.GridSize * scale * 0.5;
            if (step >= 4)
            {
                var gridPen = new Pen(Named("grid", CoreColor.LightGray).ToBrush(), 1);
                for (var x = offset.X % step; x < Bounds.Width; x += step)
                    context.DrawLine(gridPen, new Point(Math.Round(x) + 0.5, 0), new Point(Math.Round(x) + 0.5, Bounds.Height));
                for (var y = offset.Y % step; y < Bounds.Height; y += step)
                    context.DrawLine(gridPen, new Point(0, Math.Round(y) + 0.5), new Point(Bounds.Width, Math.Round(y) + 0.5));
            }
        }

        using var _ = context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offset));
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

        DrawRoom(context, theme, left, fill, border, lineWidth, false, 3);
        DrawRoom(context, theme, right, fill, border, lineWidth, true, 5);

        if (Compact) return;
        DrawText(context, "Lighthouse", theme.RoomFont, roomText, left, 0.38);
        DrawText(context, "top of the stairs", theme.SubtitleFont, Named("subTitle", roomText), left, 0.72);
        DrawText(context, "Cellar", theme.RoomFont, roomText, right, 0.5);
        DrawText(context, "east", theme.LineFont, Named("lineText", line),
            new CoreRect(left.Right, (float)(y - theme.TextOffset - theme.LineFont.Size * 1.6), right.X - left.Right, 14), 0.5);
        var objects = Format("lamp\nbrass key", theme.ObjectFont, Named("smallText", border));
        context.DrawText(objects, new Point(left.X + 2, left.Bottom + Math.Clamp(theme.ObjectListOffset, 0, 30) + 2));
    }

    private static void DrawRoom(DrawingContext context, MapTheme theme, CoreRect bounds, CoreColor fill, CoreColor border,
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
        if (dark)
        {
            // a dark room's shaded corner
            var size = Math.Clamp(theme.DarknessStripeSize, 6, bounds.Height / 2);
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
    }

    private static void DrawText(DrawingContext context, string text, ThemeFont font, CoreColor color, CoreRect bounds, double down)
    {
        var formatted = Format(text, font, color);
        formatted.TextAlignment = TextAlignment.Center;
        formatted.MaxTextWidth = Math.Max(1, bounds.Width - 6);
        context.DrawText(formatted, new Point(bounds.X + 3, bounds.Y + (bounds.Height - formatted.Height) * down));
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
