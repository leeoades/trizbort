using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Trizbort.Avalonia.Controls;

public sealed class CountryFlag : Control
{
    private static readonly IBrush Black = new SolidColorBrush(Color.FromRgb(0x00, 0x00, 0x00));
    private static readonly IBrush Blue = new SolidColorBrush(Color.FromRgb(0x01, 0x33, 0x99));
    private static readonly IBrush Gold = new SolidColorBrush(Color.FromRgb(0xFF, 0xCC, 0x00));
    private static readonly IBrush Red = new SolidColorBrush(Color.FromRgb(0xC8, 0x10, 0x2E));
    private static readonly IBrush White = Brushes.White;

    public static readonly StyledProperty<string?> CountryCodeProperty =
        AvaloniaProperty.Register<CountryFlag, string?>(nameof(CountryCode));

    static CountryFlag()
    {
        AffectsRender<CountryFlag>(CountryCodeProperty);
    }

    public string? CountryCode
    {
        get => GetValue(CountryCodeProperty);
        set => SetValue(CountryCodeProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize) => new(30, 20);

    public override void Render(DrawingContext context)
    {
        base.Render(context);
        var bounds = new Rect(Bounds.Size);
        if (bounds.Width <= 0 || bounds.Height <= 0) return;

        using (context.PushClip(bounds))
        {
            switch (CountryCode?.ToUpperInvariant())
            {
                case "DE": DrawGermany(context, bounds); break;
                case "ES": DrawSpain(context, bounds); break;
                case "GB": DrawUnitedKingdom(context, bounds); break;
                case "US": DrawUnitedStates(context, bounds); break;
            }
        }

        if (IsSupported(CountryCode))
            context.DrawRectangle(null, new Pen(new SolidColorBrush(Color.FromArgb(0x66, 0x00, 0x00, 0x00))), bounds);
    }

    private static void DrawGermany(DrawingContext context, Rect bounds)
    {
        var stripeHeight = bounds.Height / 3;
        context.DrawRectangle(Black, null, new Rect(bounds.X, bounds.Y, bounds.Width, stripeHeight));
        context.DrawRectangle(Red, null, new Rect(bounds.X, bounds.Y + stripeHeight, bounds.Width, stripeHeight));
        context.DrawRectangle(Gold, null, new Rect(bounds.X, bounds.Y + stripeHeight * 2, bounds.Width, bounds.Height - stripeHeight * 2));
    }

    private static void DrawSpain(DrawingContext context, Rect bounds)
    {
        var stripeHeight = bounds.Height / 4;
        context.DrawRectangle(Red, null, new Rect(bounds.X, bounds.Y, bounds.Width, stripeHeight));
        context.DrawRectangle(Gold, null, new Rect(bounds.X, bounds.Y + stripeHeight, bounds.Width, stripeHeight * 2));
        context.DrawRectangle(Red, null, new Rect(bounds.X, bounds.Y + stripeHeight * 3, bounds.Width, stripeHeight));
    }

    private static void DrawUnitedKingdom(DrawingContext context, Rect bounds)
    {
        context.DrawRectangle(Blue, null, bounds);
        var centre = new Point(bounds.X + bounds.Width / 2, bounds.Y + bounds.Height / 2);
        context.DrawLine(new Pen(White, bounds.Height * 0.28), new Point(bounds.X, bounds.Y), new Point(bounds.Right, bounds.Bottom));
        context.DrawLine(new Pen(White, bounds.Height * 0.28), new Point(bounds.Right, bounds.Y), new Point(bounds.X, bounds.Bottom));
        context.DrawLine(new Pen(Red, bounds.Height * 0.11), new Point(bounds.X, bounds.Y), new Point(bounds.Right, bounds.Bottom));
        context.DrawLine(new Pen(Red, bounds.Height * 0.11), new Point(bounds.Right, bounds.Y), new Point(bounds.X, bounds.Bottom));
        context.DrawLine(new Pen(White, bounds.Height * 0.36), new Point(bounds.X, centre.Y), new Point(bounds.Right, centre.Y));
        context.DrawLine(new Pen(White, bounds.Height * 0.36), new Point(centre.X, bounds.Y), new Point(centre.X, bounds.Bottom));
        context.DrawLine(new Pen(Red, bounds.Height * 0.18), new Point(bounds.X, centre.Y), new Point(bounds.Right, centre.Y));
        context.DrawLine(new Pen(Red, bounds.Height * 0.18), new Point(centre.X, bounds.Y), new Point(centre.X, bounds.Bottom));
    }

    private static void DrawUnitedStates(DrawingContext context, Rect bounds)
    {
        var stripeHeight = bounds.Height / 13;
        for (var stripe = 0; stripe < 13; stripe++)
        {
            context.DrawRectangle(stripe % 2 == 0 ? Red : White, null,
                new Rect(bounds.X, bounds.Y + stripe * stripeHeight, bounds.Width, stripeHeight + 0.1));
        }

        var canton = new Rect(bounds.X, bounds.Y, bounds.Width * 0.4, stripeHeight * 7);
        context.DrawRectangle(Blue, null, canton);
        for (var row = 0; row < 5; row++)
        {
            for (var column = 0; column < 6; column++)
            {
                var centre = new Point(
                    canton.X + canton.Width * (column + 0.5) / 6,
                    canton.Y + canton.Height * (row + 0.5) / 5);
                context.DrawEllipse(White, null, centre, 0.45, 0.45);
            }
        }
    }

    private static bool IsSupported(string? countryCode) =>
        countryCode?.ToUpperInvariant() is "DE" or "ES" or "GB" or "US";
}
