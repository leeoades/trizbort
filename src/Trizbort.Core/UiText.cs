namespace Trizbort;

/// <summary>
///   Text for the user, without the words: a key the app looks up in its language (lang/en-GB.json and the language
///   packs), and the values for its blanks ({0}, {1}). Core has no displayable text of its own, so it says what to
///   show this way and the app (the view) words it (Lee, 29 Nov 2026).
/// </summary>
public sealed record UiText(string Key, params object[] Args)
{
  /// <summary>The user's own words (a room's or region's name), shown as they are.</summary>
  public static UiText Plain(string text) => new(null, text);

  /// <summary>Shown as it is, not looked up.</summary>
  public bool IsPlain => Key == null;

  /// <summary>The same key and the same values.</summary>
  public bool Equals(UiText other)
  {
    return other is not null && Key == other.Key &&
           System.Linq.Enumerable.SequenceEqual(Args ?? System.Array.Empty<object>(), other.Args ?? System.Array.Empty<object>());
  }

  public override int GetHashCode()
  {
    var hash = Key?.GetHashCode() ?? 0;
    foreach (var arg in Args ?? System.Array.Empty<object>()) hash = hash * 31 + (arg?.GetHashCode() ?? 0);
    return hash;
  }

  public override string ToString() => Key == null ? $"\"{Args?[0]}\"" : $"{Key}({string.Join(", ", Args ?? System.Array.Empty<object>())})";
}
