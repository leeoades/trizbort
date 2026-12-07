using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using Trizbort.Avalonia.Drawing;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Setup;
using CoreRect = Trizbort.Domain.Misc.Rect;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   A sample label drawn in a style's look, as the map draws labels (shape, outline, background, font, colour), on
///   the map's canvas colour and grid. Lee, 24 Nov 2026.
/// </summary>
public sealed class LabelStylePreview : Control
{
    public static readonly StyledProperty<ResolvedLabelStyle?> LookProperty =
        AvaloniaProperty.Register<LabelStylePreview, ResolvedLabelStyle?>(nameof(Look));

    public static readonly StyledProperty<string> SampleProperty =
        AvaloniaProperty.Register<LabelStylePreview, string>(nameof(Sample), "The Lighthouse\nA label in this style");

    /// <summary>The sample is a note's Markdown, drawn as the map draws notes (Lee, 4 Dec 2026).</summary>
    public static readonly StyledProperty<bool> MarkdownProperty =
        AvaloniaProperty.Register<LabelStylePreview, bool>(nameof(Markdown));

    /// <summary>The canvas and grid colours to draw on (a theme's, in the designer); unset: the map's.</summary>
    public static readonly StyledProperty<System.Drawing.Color?> CanvasColorProperty =
        AvaloniaProperty.Register<LabelStylePreview, System.Drawing.Color?>(nameof(CanvasColor));

    public static readonly StyledProperty<System.Drawing.Color?> GridColorProperty =
        AvaloniaProperty.Register<LabelStylePreview, System.Drawing.Color?>(nameof(GridColor));

    /// <summary>The colour of table lines where the style doesn't say (a theme's border colour, in the designer).</summary>
    public static readonly StyledProperty<System.Drawing.Color?> RuleColorProperty =
        AvaloniaProperty.Register<LabelStylePreview, System.Drawing.Color?>(nameof(RuleColor));

    static LabelStylePreview()
    {
        AffectsRender<LabelStylePreview>(LookProperty, SampleProperty, MarkdownProperty, CanvasColorProperty,
            GridColorProperty, RuleColorProperty);
        AffectsMeasure<LabelStylePreview>(LookProperty, SampleProperty, MarkdownProperty);
    }

    public bool Markdown
    {
        get => GetValue(MarkdownProperty);
        set => SetValue(MarkdownProperty, value);
    }

    public System.Drawing.Color? CanvasColor
    {
        get => GetValue(CanvasColorProperty);
        set => SetValue(CanvasColorProperty, value);
    }

    public System.Drawing.Color? GridColor
    {
        get => GetValue(GridColorProperty);
        set => SetValue(GridColorProperty, value);
    }

    public System.Drawing.Color? RuleColor
    {
        get => GetValue(RuleColorProperty);
        set => SetValue(RuleColorProperty, value);
    }

    public ResolvedLabelStyle? Look
    {
        get => GetValue(LookProperty);
        set => SetValue(LookProperty, value);
    }

    public string Sample
    {
        get => GetValue(SampleProperty);
        set => SetValue(SampleProperty, value);
    }

    /// <summary>Where the box is drawn, inside the sample: room round it for the grid to show.</summary>
    private const double MarginAcross = 16, MarginDown = 12;

    /// <summary>
    ///   A label as tall as its text needs, so a big title shows whole, not cut off (Lee, 7 Dec 2026); a note takes the
    ///   height it's given.
    /// </summary>
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Markdown || Look is not { } look) return default;
        var width = double.IsInfinity(availableSize.Width) ? double.PositiveInfinity : availableSize.Width;
        var text = Layout(look, width - MarginAcross * 2);
        return new Size(0, Math.Ceiling(text.Height + InsetOf(look) * 2 + MarginDown * 2 + 2));
    }

    private static double InsetOf(ResolvedLabelStyle look) => look.Shape == RoomShape.Ellipse ? 11.5 : 5;

    /// <summary>The sample's text as it's drawn, in a box <paramref name="boxWidth" /> wide.</summary>
    private FormattedText Layout(ResolvedLabelStyle look, double boxWidth)
    {
        var font = new ThemeFont { Name = look.FontName, Size = look.FontSize, Style = look.FontStyle };
        return new FormattedText(Sample, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, font.ToTypeface(),
            look.FontSize, look.TextColor.ToBrush())
        {
            TextAlignment = MapLabelDrawingAdapter.PlaceOf(look, false).Across,
            MaxTextWidth = double.IsInfinity(boxWidth) ? double.PositiveInfinity : Math.Max(1, boxWidth - 10)
        };
    }

    public override void Render(DrawingContext context)
    {
        context.DrawRectangle((CanvasColor ?? Settings.Color[Domain.Misc.Colors.Canvas]).ToBrush(), null, new Rect(Bounds.Size));
        // the map's grid behind, so a label without a background is plainly see-through (Lee, 25 Nov 2026)
        var step = Math.Max(8, (double)Settings.GridSize);
        var gridPen = new Pen((GridColor ?? Settings.Color[Domain.Misc.Colors.Grid]).ToBrush(), 1);
        for (var x = step / 2; x < Bounds.Width; x += step)
            context.DrawLine(gridPen, new Point(Math.Round(x) + 0.5, 0), new Point(Math.Round(x) + 0.5, Bounds.Height));
        for (var y = step / 2; y < Bounds.Height; y += step)
            context.DrawLine(gridPen, new Point(0, Math.Round(y) + 0.5), new Point(Bounds.Width, Math.Round(y) + 0.5));
        if (Look is not { } look) return;

        var bounds = new CoreRect((float)MarginAcross, (float)MarginDown, (float)Math.Max(1, Bounds.Width - MarginAcross * 2),
            (float)Math.Max(1, Bounds.Height - MarginDown * 2));
        var geometry = look.Shape switch
        {
            RoomShape.RoundedCorners => DrawingAdapters.CreateRoundedRectangleGeometry(bounds, new CornerRadii(), Settings.HandDrawn, 7),
            RoomShape.Ellipse => DrawingAdapters.CreateEllipseGeometry(bounds, Settings.HandDrawn, 7),
            RoomShape.Octagonal => DrawingAdapters.CreateOctagonalGeometry(bounds, new CornerRadii(), Settings.HandDrawn, 7),
            _ => DrawingAdapters.CreateSquareGeometry(bounds, Settings.HandDrawn, 7)
        };
        var fill = look.HasBackground ? look.BackgroundColor.ToBrush() : null;
        var pen = look.BorderStyle == BorderDashStyle.None
            ? null
            : look.BorderColor.ToPen(Settings.LineWidth, look.BorderStyle.ToDashStyle());
        if (fill != null || pen != null) context.DrawGeometry(fill, pen, geometry);

        var font = new ThemeFont { Name = look.FontName, Size = look.FontSize, Style = look.FontStyle };
        var (across, down) = MapLabelDrawingAdapter.PlaceOf(look, Markdown);
        if (Markdown)
        {
            var rule = look.RuleColor.IsEmpty ? RuleColor ?? Settings.Color[Domain.Misc.Colors.Border] : look.RuleColor;
            var noteInset = MapLabelDrawingAdapter.InsetOf(look.Shape, true);
            var area = new Rect(bounds.Left + noteInset, bounds.Top + noteInset, Math.Max(1, bounds.Width - noteInset * 2),
                Math.Max(1, bounds.Height - noteInset * 2));
            var note = MarkdownLabelRenderer.Lay(Sample, area, font.ToTypeface(), look.FontSize, look.TextColor.ToBrush(),
                (look.LinkColor.IsEmpty ? ResolvedLabelStyle.UsualLinkColor : look.LinkColor).ToBrush(), rule.ToPen(1), across,
                look.HeadingColor.IsEmpty ? null : look.HeadingColor.ToBrush(), look.HeadingSize);
            using (context.PushClip(area))
                note.Draw(context);
            return;
        }

        var text = Layout(look, bounds.Width);
        var inset = InsetOf(look);
        var room = Math.Max(0, bounds.Height - inset * 2 - text.Height);
        context.DrawText(text, new Point(bounds.Left + 5, bounds.Top + inset + room * down));
    }
}
