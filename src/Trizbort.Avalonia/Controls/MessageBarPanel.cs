using Avalonia;
using Avalonia.Controls;

namespace Trizbort.Avalonia.Controls;

/// <summary>
///   A bar's message and its buttons (Lee, 7 Dec 2026: in a narrower window the update bar's message ran on under its
///   buttons). The first child is the message, the second the buttons. The message wraps beside the buttons while it
///   has at least <see cref="MinMessageWidth" />; when it wouldn't, the buttons go on a row of their own under it, to
///   the right, and wrap there too if they're wider than the bar (put them in a WrapPanel).
/// </summary>
public sealed class MessageBarPanel : Panel
{
    public static readonly StyledProperty<double> MinMessageWidthProperty =
        AvaloniaProperty.Register<MessageBarPanel, double>(nameof(MinMessageWidth), 320);

    public static readonly StyledProperty<double> SpacingProperty =
        AvaloniaProperty.Register<MessageBarPanel, double>(nameof(Spacing), 10);

    static MessageBarPanel()
    {
        AffectsMeasure<MessageBarPanel>(MinMessageWidthProperty, SpacingProperty);
    }

    /// <summary>The narrowest the message is let be beside the buttons.</summary>
    public double MinMessageWidth
    {
        get => GetValue(MinMessageWidthProperty);
        set => SetValue(MinMessageWidthProperty, value);
    }

    /// <summary>Between the message and the buttons, across or down.</summary>
    public double Spacing
    {
        get => GetValue(SpacingProperty);
        set => SetValue(SpacingProperty, value);
    }

    /// <summary>True when the buttons are on their own row (for tests).</summary>
    public bool ButtonsBelow { get; private set; }

    private Control? Message => Children.Count > 0 ? Children[0] : null;
    private Control? Buttons => Children.Count > 1 ? Children[1] : null;

    protected override Size MeasureOverride(Size availableSize)
    {
        var message = Message;
        var buttons = Buttons;
        if (message == null) return default;
        if (buttons == null || !buttons.IsVisible)
        {
            ButtonsBelow = false;
            message.Measure(availableSize);
            return message.DesiredSize;
        }

        buttons.Measure(Size.Infinity);
        var buttonsWidth = buttons.DesiredSize.Width;
        var width = availableSize.Width;
        var besideWidth = width - buttonsWidth - Spacing;
        ButtonsBelow = !double.IsInfinity(width) && besideWidth < MinMessageWidth;

        if (!ButtonsBelow)
        {
            message.Measure(new Size(Math.Max(0, besideWidth), availableSize.Height));
            return new Size(
                double.IsInfinity(width) ? message.DesiredSize.Width + Spacing + buttonsWidth : width,
                Math.Max(message.DesiredSize.Height, buttons.DesiredSize.Height));
        }

        message.Measure(new Size(width, double.PositiveInfinity));
        buttons.Measure(new Size(width, double.PositiveInfinity));
        return new Size(width, message.DesiredSize.Height + Spacing / 2 + buttons.DesiredSize.Height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        var message = Message;
        var buttons = Buttons;
        if (message == null) return finalSize;
        if (buttons == null || !buttons.IsVisible)
        {
            message.Arrange(new Rect(finalSize));
            return finalSize;
        }

        var b = buttons.DesiredSize;
        if (!ButtonsBelow)
        {
            var messageWidth = Math.Max(0, finalSize.Width - b.Width - Spacing);
            message.Arrange(new Rect(0, (finalSize.Height - message.DesiredSize.Height) / 2, messageWidth,
                message.DesiredSize.Height));
            buttons.Arrange(new Rect(finalSize.Width - b.Width, (finalSize.Height - b.Height) / 2, b.Width, b.Height));
            return finalSize;
        }

        message.Arrange(new Rect(0, 0, finalSize.Width, message.DesiredSize.Height));
        var below = message.DesiredSize.Height + Spacing / 2;
        var width = Math.Min(b.Width, finalSize.Width);
        buttons.Arrange(new Rect(finalSize.Width - width, below, width, b.Height));
        return finalSize;
    }
}
