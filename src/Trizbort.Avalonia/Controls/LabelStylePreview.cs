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

        var bounds = new CoreRect(16, 12, (float)Math.Max(1, Bounds.Width - 32), (float)Math.Max(1, Bounds.Height - 24));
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

        var text = new FormattedText(Sample, CultureInfo.CurrentCulture, FlowDirection.LeftToRight, font.ToTypeface(),
            look.FontSize, look.TextColor.ToBrush())
        {
            TextAlignment = across,
            MaxTextWidth = Math.Max(1, bounds.Width - 10)
        };
        var inset = look.Shape == RoomShape.Ellipse ? 11.5 : 5;
        var room = Math.Max(0, bounds.Height - inset * 2 - text.Height);
        context.DrawText(text, new Point(bounds.Left + 5, bounds.Top + inset + room * down));
    }
}
