using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless.NUnit;
using Avalonia.Layout;
using Shouldly;
using Trizbort.Avalonia.Controls;

namespace Trizbort.Avalonia.Tests;

/// <summary>The update bar's layout (Lee, 7 Dec 2026: in a narrower window its message ran on under its buttons).</summary>
public class MessageBarPanelTests
{
    private static (MessageBarPanel bar, TextBlock message, WrapPanel buttons) Bar()
    {
        var message = new TextBlock
        {
            Text = "Test build 5 of “Labels and notes styles” is ready to try. What's changed: Label Properties' Style tab " +
                   "shows the whole label",
            TextWrapping = global::Avalonia.Media.TextWrapping.Wrap
        };
        var buttons = new WrapPanel { ItemSpacing = 6, LineSpacing = 6, HorizontalAlignment = HorizontalAlignment.Right };
        foreach (var text in new[] { "Restart to Update", "What's New", "Send Feedback...", "Back to the Normal Version", "Hide" })
            buttons.Children.Add(new Button { Content = text, Width = 150 });
        var bar = new MessageBarPanel { Children = { message, buttons } };
        return (bar, message, buttons);
    }

    private static void Layout(MessageBarPanel bar, double width)
    {
        bar.Measure(new Size(width, double.PositiveInfinity));
        bar.Arrange(new Rect(0, 0, width, bar.DesiredSize.Height));
    }

    [AvaloniaTest]
    public void WithRoom_TheMessageWrapsBesideTheButtons_WithoutRunningUnderThem()
    {
        var (bar, message, buttons) = Bar();
        Layout(bar, 1400);

        bar.ButtonsBelow.ShouldBeFalse();
        message.Bounds.Right.ShouldBeLessThanOrEqualTo(buttons.Bounds.Left);
        buttons.Bounds.Right.ShouldBe(1400, 0.5);
    }

    [AvaloniaTest]
    public void InANarrowWindow_TheButtonsGoUnderTheMessage_AndWrap()
    {
        var (bar, message, buttons) = Bar();
        Layout(bar, 600);

        bar.ButtonsBelow.ShouldBeTrue();
        buttons.Bounds.Top.ShouldBeGreaterThanOrEqualTo(message.Bounds.Bottom);
        buttons.Bounds.Width.ShouldBeLessThanOrEqualTo(600);
        message.Bounds.Width.ShouldBe(600, 0.5);
    }
}
