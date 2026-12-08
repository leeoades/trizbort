using System.Globalization;
using Avalonia;
using Avalonia.Media;
using Trizbort.Domain.Elements;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;
using CoreRect = Trizbort.Domain.Misc.Rect;

namespace Trizbort.Avalonia.Drawing;

/// <summary>
///   Draws a room property's mark on a room: a shaded corner, a band along an edge, a pattern over the room, or a
///   badge. Marks go on top of the room's fill and inside its outline, and never change its fill or border colour, so
///   regions and room styles still decide those. Dark keeps the original Trizbort corner. Lee, 29 Nov 2026.
/// </summary>
public static class RoomPropertyMarks
{
    /// <summary>Draws <paramref name="property" />'s mark in <paramref name="bounds" />, clipped to the room's outline.</summary>
    public static void Draw(DrawingContext context, RoomProperty property, CoreRect bounds, Geometry outline, CoreColor border,
        RoomShape shape, CornerRadii? corners, float darkCornerSize)
    {
        var color = property.ColorOr(border);
        var brush = color.ToBrush();
        var r = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        var size = Math.Clamp(property.Size, 2, Math.Max(2, Math.Min(r.Width, r.Height) / 2));

        if (property.Mark == PropertyMark.Badge)
        {
            DrawBadge(context, property, r, color, size);
            return;
        }

        using (context.PushGeometryClip(outline))
        {
            switch (property.Mark)
            {
                case PropertyMark.Corner when property.IsDark && property.Corner == MarkCorner.TopRight:
                    // the original dark-room corner, sized by shape as Trizbort always did
                    var tri = RoomDrawingAdapter.GetDarknessTriangle(bounds, shape, corners, darkCornerSize);
                    context.DrawGeometry(brush, null, Polygon(tri.Select(v => new Point(v.X, v.Y)).ToArray()));
                    break;
                case PropertyMark.Corner:
                    var s = property.IsDark ? Math.Clamp(darkCornerSize, 2, Math.Min(r.Width, r.Height) / 2) : size;
                    context.DrawGeometry(brush, null, CornerTriangle(r, property.Corner, s, shape, corners));
                    break;
                case PropertyMark.EdgeBand:
                    DrawBand(context, property, r, color, size);
                    break;
                case PropertyMark.Pattern:
                    DrawPattern(context, property.Pattern, r, color, Math.Clamp(property.Size, 6, 40));
                    break;
            }
        }
    }

    /// <summary>
    ///   Where <paramref name="property" />'s mark sits solidly on a room drawn at <paramref name="bounds" />: a badge's
    ///   box, a corner's square, an edge band's strip. A pattern covers the whole room lightly, so it has none (null).
    ///   An object list inside the room keeps clear of these (Lee, 30 Nov 2026).
    /// </summary>
    public static Rect? Footprint(RoomProperty property, CoreRect bounds, float darkCornerSize)
    {
        var r = new Rect(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        var size = Math.Clamp(property.Size, 2, Math.Max(2, Math.Min(r.Width, r.Height) / 2));
        Rect AtCorner(double s, double inset) => property.Corner switch
        {
            MarkCorner.TopLeft => new Rect(r.X + inset, r.Y + inset, s, s),
            MarkCorner.TopRight => new Rect(r.Right - inset - s, r.Y + inset, s, s),
            MarkCorner.BottomLeft => new Rect(r.X + inset, r.Bottom - inset - s, s, s),
            _ => new Rect(r.Right - inset - s, r.Bottom - inset - s, s, s)
        };
        return property.Mark switch
        {
            PropertyMark.Badge => AtCorner(size, 4),
            PropertyMark.Corner => AtCorner(property.IsDark ? Math.Clamp(darkCornerSize, 2, Math.Min(r.Width, r.Height) / 2) : size, 0),
            PropertyMark.EdgeBand => property.Edge switch
            {
                MarkEdge.Top => new Rect(r.X, r.Y, r.Width, size),
                MarkEdge.Left => new Rect(r.X, r.Y, size, r.Height),
                MarkEdge.Right => new Rect(r.Right - size, r.Y, size, r.Height),
                _ => new Rect(r.X, r.Bottom - size, r.Width, size)
            },
            _ => null
        };
    }

    /// <summary>The marks a room shows: Dark's (when it's dark), then each of its properties the map lists.</summary>
    public static IEnumerable<RoomProperty> Of(Room room)
    {
        if (room.IsDark) yield return Settings.FindRoomProperty(RoomProperty.Dark) ?? RoomProperties.Defaults()[0];
        foreach (var name in room.Properties)
            if (Settings.FindRoomProperty(name) is { IsDark: false } property)
                yield return property;
    }

    /// <summary>
    ///   How far in from a corner of the box the room's outline is, along each side: nothing for a square room, a
    ///   quarter of each side for an octagon (its cut corners), and where the 45° tangent meets the sides for an
    ///   ellipse or a rounded corner. A corner mark is measured from there, so it shows at its size on every shape.
    /// </summary>
    public static (double X, double Y) CornerReach(double width, double height, RoomShape shape, double? radius)
    {
        const double tangent = 2 - 1.4142135623730951; // where a 45° tangent to a quarter circle meets its sides
        return shape switch
        {
            RoomShape.Octagonal => (width / 4, height / 4),
            RoomShape.Ellipse => (width / 2 * tangent, height / 2 * tangent),
            RoomShape.RoundedCorners when radius is { } r => (r * tangent, r * tangent),
            _ => (0, 0)
        };
    }

    /// <summary>A corner mark of <paramref name="size" />, beyond the room's outline at that corner.</summary>
    public static Geometry CornerTriangle(Rect r, MarkCorner corner, double size, RoomShape shape = RoomShape.SquareCorners,
        CornerRadii? corners = null)
    {
        var radius = corner switch
        {
            MarkCorner.TopLeft => corners?.TopLeft,
            MarkCorner.BottomLeft => corners?.BottomLeft,
            MarkCorner.BottomRight => corners?.BottomRight,
            _ => corners?.TopRight
        };
        var (reachX, reachY) = CornerReach(r.Width, r.Height, shape, shape == RoomShape.RoundedCorners ? radius ?? 15 : null);
        var (dx, dy) = (Math.Min(reachX + size, r.Width), Math.Min(reachY + size, r.Height));
        return corner switch
        {
            MarkCorner.TopLeft => Polygon(r.TopLeft, r.TopLeft + new Vector(dx, 0), r.TopLeft + new Vector(0, dy)),
            MarkCorner.BottomLeft => Polygon(r.BottomLeft, r.BottomLeft + new Vector(dx, 0), r.BottomLeft + new Vector(0, -dy)),
            MarkCorner.BottomRight => Polygon(r.BottomRight, r.BottomRight + new Vector(-dx, 0), r.BottomRight + new Vector(0, -dy)),
            _ => Polygon(r.TopRight, r.TopRight + new Vector(-dx, 0), r.TopRight + new Vector(0, dy))
        };
    }

    private static void DrawBand(DrawingContext context, RoomProperty property, Rect r, CoreColor color, double thickness)
    {
        var horizontal = property.Edge is MarkEdge.Top or MarkEdge.Bottom;
        var band = property.Edge switch
        {
            MarkEdge.Top => new Rect(r.X, r.Y, r.Width, thickness),
            MarkEdge.Left => new Rect(r.X, r.Y, thickness, r.Height),
            MarkEdge.Right => new Rect(r.Right - thickness, r.Y, thickness, r.Height),
            _ => new Rect(r.X, r.Bottom - thickness, r.Width, thickness)
        };
        switch (property.Band)
        {
            case EdgeBandStyle.Solid:
                context.DrawRectangle(color.ToBrush(), null, band);
                break;
            case EdgeBandStyle.Dotted:
            {
                var pen = new Pen(color.ToBrush(), Math.Max(1.5, thickness / 3), new DashStyle(new double[] { 0.1, 2.2 }, 0), PenLineCap.Round);
                var mid = horizontal ? new Point(0, band.Center.Y) : new Point(band.Center.X, 0);
                if (horizontal) context.DrawLine(pen, new Point(band.X + 2, mid.Y), new Point(band.Right - 2, mid.Y));
                else context.DrawLine(pen, new Point(mid.X, band.Y + 2), new Point(mid.X, band.Bottom - 2));
                break;
            }
            default:
            {
                // two rows of waves
                var pen = new Pen(color.ToBrush(), Math.Max(1, thickness / 7));
                var wave = Math.Max(6, thickness * 1.2);
                for (var row = 0; row < 2; row++)
                {
                    var geometry = new StreamGeometry();
                    using (var g = geometry.Open())
                    {
                        if (horizontal)
                        {
                            var y = band.Y + band.Height * (row == 0 ? 0.3 : 0.75);
                            g.BeginFigure(new Point(band.X, y), false);
                            for (var x = band.X; x < band.Right; x += wave)
                                g.QuadraticBezierTo(new Point(x + wave / 2, y - thickness / 4), new Point(x + wave, y));
                        }
                        else
                        {
                            var x = band.X + band.Width * (row == 0 ? 0.3 : 0.75);
                            g.BeginFigure(new Point(x, band.Y), false);
                            for (var y = band.Y; y < band.Bottom; y += wave)
                                g.QuadraticBezierTo(new Point(x - thickness / 4, y + wave / 2), new Point(x, y + wave));
                        }

                        g.EndFigure(false);
                    }

                    context.DrawGeometry(null, pen, geometry);
                }

                break;
            }
        }
    }

    private static void DrawPattern(DrawingContext context, MarkPattern pattern, Rect r, CoreColor color, double spacing)
    {
        var faint = CoreColor.FromArgb(150, color.R, color.G, color.B).ToBrush();
        var pen = new Pen(faint, 1);
        switch (pattern)
        {
            case MarkPattern.Hatch:
                for (var d = -r.Height; d < r.Width; d += spacing)
                    context.DrawLine(pen, new Point(r.X + d, r.Bottom), new Point(r.X + d + r.Height, r.Y));
                break;
            case MarkPattern.Grid:
                for (var x = r.X + spacing / 2; x < r.Right; x += spacing) context.DrawLine(pen, new Point(x, r.Y), new Point(x, r.Bottom));
                for (var y = r.Y + spacing / 2; y < r.Bottom; y += spacing) context.DrawLine(pen, new Point(r.X, y), new Point(r.Right, y));
                break;
            case MarkPattern.Stars:
            {
                // scattered small stars, the same each time
                var random = new Random(7);
                var count = (int)(r.Width * r.Height / (spacing * spacing));
                for (var i = 0; i < count; i++)
                {
                    var p = new Point(r.X + random.NextDouble() * r.Width, r.Y + random.NextDouble() * r.Height);
                    var arm = 1 + random.NextDouble() * 1.5;
                    context.DrawLine(pen, p + new Vector(-arm, 0), p + new Vector(arm, 0));
                    context.DrawLine(pen, p + new Vector(0, -arm), p + new Vector(0, arm));
                }

                break;
            }
            default:
                for (var y = r.Y + spacing / 2; y < r.Bottom; y += spacing)
                for (var x = r.X + spacing / 2 + ((int)((y - r.Y) / spacing) % 2) * spacing / 2; x < r.Right; x += spacing)
                    context.DrawEllipse(faint, null, new Point(x, y), 1.4, 1.4);
                break;
        }
    }

    private static void DrawBadge(DrawingContext context, RoomProperty property, Rect r, CoreColor color, double size)
    {
        var inset = 4.0;
        var centre = property.Corner switch
        {
            MarkCorner.TopLeft => new Point(r.X + inset + size / 2, r.Y + inset + size / 2),
            MarkCorner.TopRight => new Point(r.Right - inset - size / 2, r.Y + inset + size / 2),
            MarkCorner.BottomLeft => new Point(r.X + inset + size / 2, r.Bottom - inset - size / 2),
            _ => new Point(r.Right - inset - size / 2, r.Bottom - inset - size / 2)
        };
        var box = new Rect(centre.X - size / 2, centre.Y - size / 2, size, size);
        if (property.BadgeShape == BadgeShape.Square) context.DrawRectangle(color.ToBrush(), null, box, 2, 2);
        else context.DrawEllipse(color.ToBrush(), null, centre, size / 2, size / 2);

        var text = (property.BadgeText ?? string.Empty).Trim();
        if (text.Length == 0) return;
        var light = color.GetBrightness() < 0.6 || color.R * 0.299 + color.G * 0.587 + color.B * 0.114 < 150;
        var formatted = new FormattedText(text, CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
            new Typeface(FontFamily.Default, FontStyle.Normal, FontWeight.Bold), size * 0.7,
            light ? Brushes.White : Brushes.Black);
        context.DrawText(formatted, new Point(centre.X - formatted.Width / 2, centre.Y - formatted.Height / 2));
    }

    private static Geometry Polygon(params Point[] points)
    {
        var geometry = new StreamGeometry();
        using (var g = geometry.Open())
        {
            g.BeginFigure(points[0], true);
            for (var i = 1; i < points.Length; i++) g.LineTo(points[i]);
            g.EndFigure(true);
        }

        return geometry;
    }
}
