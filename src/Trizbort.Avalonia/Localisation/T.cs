using Avalonia.Markup.Xaml;
using Trizbort.Localisation;

namespace Trizbort.Avalonia.Localisation;

/// <summary>
///   Text in the app's language, in XAML: <c>Content="{l:T appSettings.ok}"</c> with
///   <c>xmlns:l="using:Trizbort.Avalonia.Localisation"</c>. The key's English (UK) text is in lang/en-GB.json, and what
///   it is (for translators) in lang/context.csv. The language is fixed when the app starts, so the text is too.
/// </summary>
public sealed class T : MarkupExtension
{
    public T()
    {
    }

    public T(string key)
    {
        Key = key;
    }

    public string Key { get; set; } = string.Empty;

    public override object ProvideValue(IServiceProvider serviceProvider)
    {
        return Strings.Get(Key);
    }
}
