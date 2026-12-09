using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Media;
using Trizbort.Avalonia.Localisation;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;
using CoreColor = System.Drawing.Color;
using CoreColors = Trizbort.Domain.Misc.Colors;
using CoreRect = Trizbort.Domain.Misc.Rect;
using CoreVector = Trizbort.Domain.Misc.Vector;
using Region = Trizbort.Domain.Misc.Region;

namespace Trizbort.Avalonia.Drawing;

/// <summary>
///   Draws the map key (Lee, 9 Dec 2026): a box in the map's colours with "Key" at the top, then a line for each thing
///   the map uses: a little sample (the start or end sign, a room with a property's mark, a region's colours) and its
///   name. It's sized to fit as it's drawn.
/// </summary>
public static class MapKeyDrawingAdapter
{
    private const double Padding = 10;
    private const double SampleWidth = 34;
    private const double SampleHeight = 22;
    private const double Gap = 8;
    private const double RowGap = 4;

    public static void DrawMapKey(this MapKey key, DrawingContext context, bool isSelected, bool isHover)
    {
        var entries = MapKey.EntriesFor(key.Project);
        var ink = Settings.Color[CoreColors.Border];
        var canvas = Settings.Color[CoreColors.Canvas];
        var inkBrush = ink.ToBrush();

        var titleFont = Settings.RoomFontMetadata;
        var rowFont = Settings.ObjectFontMetadata;
        var title = Text(Strings.Text("mapKey.title", "Key"), titleFont, inkBrush, bold: true);
        var rows = entries.Select(entry => Text(entry.Name, rowFont, inkBrush)).ToList();
        FormattedText? empty = entries.Count == 0
            ? Text(Strings.Text("mapKey.empty", "Nothing to explain yet"), rowFont, inkBrush, italic: true)
            : null;

        // the size: the title, then a row per entry (the sample beside its name)
        var rowHeights = rows.Select(row => Math.Max(SampleHeight, row.Height)).ToList();
        var width = Math.Max(title.Width, empty?.Width ?? 0);
        if (rows.Count > 0) width = Math.Max(width, SampleWidth + Gap + rows.Max(row => row.Width));
        var height = title.Height + RowGap * 2 + (empty?.Height ?? 0) + rowHeights.Sum() + RowGap * Math.Max(0, rows.Count - 1);
        width = Math.Ceiling(width + Padding * 2);
        height = Math.Ceiling(height + Padding * 2);
        key.Fit(new CoreVector((float)width, (float)height));

        var box = new Rect(key.X, key.Y, width, height);
        var outline = isSelected
            ? Settings.Color[CoreColors.SelectedLine].ToPen(Settings.LineWidth + 1.5)
            : isHover
                ? Settings.Color[CoreColors.HoverLine].ToPen(Settings.LineWidth + 1.0)
                : ink.ToPen(Math.Max(1, Settings.LineWidth * 0.75));
        context.DrawRectangle(canvas.ToBrush(), outline, box, 6, 6);

        var y = box.Y + Padding;
        context.DrawText(title, new Point(box.X + Padding, y));
        y += title.Height + RowGap * 2;
        if (empty != null) context.DrawText(empty, new Point(box.X + Padding, y));

        for (var index = 0; index < entries.Count; index++)
        {
            var rowHeight = rowHeights[index];
            var sample = new Rect(box.X + Padding, y + (rowHeight - SampleHeight) / 2, SampleWidth, SampleHeight);
            DrawSample(context, entries[index], sample, ink);
            context.DrawText(rows[index], new Point(sample.Right + Gap, y + (rowHeight - rows[index].Height) / 2));
            y += rowHeight + RowGap;
        }
    }

    private static FormattedText Text(string text, ThemeFont font, IBrush brush, bool bold = false, bool italic = false)
    {
        var typeface = font.ToTypeface();
        if (bold || italic)
            typeface = new Typeface(typeface.FontFamily, italic ? FontStyle.Italic : typeface.Style,
                bold ? FontWeight.SemiBold : typeface.Weight);
        return new FormattedText(text ?? string.Empty, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, typeface,
            Math.Max(6, font.Size), brush);
    }

    private static Region? DefaultRegion() =>
        Settings.Regions?.Find(r => string.Equals(r.RegionName, Region.DefaultRegion, StringComparison.OrdinalIgnoreCase));

    private static void DrawSample(DrawingContext context, MapKeyEntry entry, Rect sample, CoreColor ink)
    {
        var usual = DefaultRegion();
        var fill = usual?.RColor ?? CoreColor.White;
        var pen = ink.ToPen(1);
        switch (entry.Kind)
        {
            case MapKeyEntryKind.StartRoom:
            case MapKeyEntryKind.EndRoom:
            {
                var start = entry.Kind == MapKeyEntryKind.StartRoom;
                var radius = Math.Clamp(Settings.BadgeSize + 1, 5, 10);
                RoomDrawingAdapter.DrawSign(context, sample.Center, radius, start ? Settings.StartBadge : Settings.EndBadge,
                    Settings.Color[start ? CoreColors.StartRoom : CoreColors.EndRoom]);
                break;
            }
            case MapKeyEntryKind.Property when entry.Property != null:
            {
                var room = new CoreRect((float)sample.X, (float)sample.Y, (float)sample.Width, (float)sample.Height);
                var geometry = new RectangleGeometry(sample, 3, 3);
                context.DrawGeometry(fill.ToBrush(), pen, geometry);
                RoomPropertyMarks.Draw(context, entry.Property, room, geometry, ink, RoomShape.RoundedCorners, null,
                    (float)(SampleHeight * 0.55));
                break;
            }
            case MapKeyEntryKind.Region when entry.Region != null:
                context.DrawRectangle(entry.Region.RColor.ToBrush(), entry.Region.TextColor.ToPen(1.5), sample, 3, 3);
                break;
        }
    }
}
