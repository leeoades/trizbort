using System.Text;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.Services;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.AppSettings;
using Trizbort.Editor.Commands;
using Trizbort.Localisation;

namespace Trizbort.Avalonia.Tests;

/// <summary>
///   Language packs (Lee, 29 Nov 2026): the text is in lang/&lt;code&gt;.json, and what each piece of it is, for
///   translators, in lang/context.csv. These tests keep the packs in step with the code.
///   <para>
///     With TRIZBORT_WRITE_LANG=1 they write the packs instead of checking them: new or changed text from the code goes
///     into en-GB.json, with a row in context.csv; en-US.json gets what it's missing, in American spelling; text the
///     code no longer has is taken out. (scripts/localise-xaml.py does the same for a .axaml file.)
///   </para>
/// </summary>
[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class LanguagePackTests
{
    private static readonly bool Writing = Environment.GetEnvironmentVariable("TRIZBORT_WRITE_LANG") == "1";

    private static string LangFolder()
    {
        var directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
        while (!File.Exists(Path.Combine(directory!.FullName, "Trizbort.sln"))) directory = directory.Parent;
        return Path.Combine(directory.FullName, "lang");
    }

    private static LanguagePack Read(string code) =>
        LanguagePack.Parse(File.ReadAllText(Path.Combine(LangFolder(), code + ".json"), Encoding.UTF8));

    private static void Write(LanguagePack pack) =>
        File.WriteAllText(Path.Combine(LangFolder(), pack.Language + ".json"), pack.ToJson(), new UTF8Encoding(false));

    /// <summary>The text the code gives (commands, their menus), with where it is shown.</summary>
    private static SortedDictionary<string, (string Text, string Where, string Notes)> CodeText()
    {
        var catalogue = AppCommands.CreateCatalogue(null);
        var text = new SortedDictionary<string, (string, string, string)>(StringComparer.Ordinal);
        const string accessKey = "_ marks the access key (Alt + the letter after it): keep one, before a letter of yours";
        foreach (var command in catalogue.All)
        {
            var key = command.TextKey ?? "command." + command.Id;
            var where = command.MenuPath != null
                ? "Menu: " + string.Join(" > ", command.MenuPath.Split('/'))
                : command.ContextTargets != ContextTargets.None
                    ? "Right-click menu"
                    : "Not on a menu: a key's name, shown in tooltips and lists of keys";
            var notes = "Menu item" + (command.IsCheckedFunc != null ? " (ticked when on)" : string.Empty);
            if (command.TextKey == "command.file.exit.quit") notes += "; Mac and Linux (Windows has command.file.exit)";
            if (command.Id == "file.exit") notes += "; Windows (Mac and Linux have command.file.exit.quit)";
            if (command.Id.StartsWith("debug.", StringComparison.Ordinal)) notes += "; only with --debug (for developers)";
            if (Asked(key) is { } title) text[key] = (title, where, Mnemonic(notes, title));
            if (command.ContextTitle != null && Asked(key + ".context") is { } context)
            {
                text[key + ".context"] = (context, "Right-click menu", Mnemonic($"The same as {key}, on the right-click menu, where it needs to say more", context));
            }
            if (command.ContextSubmenu != null && Asked("contextMenu." + Strings.Slug(command.ContextSubmenu)) is { } submenu)
            {
                text["contextMenu." + Strings.Slug(command.ContextSubmenu)] = (submenu, "Right-click menu", Mnemonic("A submenu's name", submenu));
            }
            if (command.MenuPath == null) continue;
            var segments = command.MenuPath.Split('/');
            for (var i = 0; i < segments.Length; i++)
            {
                var path = string.Join("/", segments.Take(i + 1));
                var name = segments[i];
                text[Strings.MenuKey(path)] = (name, i == 0 ? "Menu bar" : "Menu: " + string.Join(" > ", segments.Take(i)),
                    i == 0 ? "A menu's name; its access key is its first letter unless you mark one with _" : "A submenu's name");
            }
        }
        // the debug menu is Developer on a Mac (View > Debug elsewhere), and Quit is Exit on Windows
        if (OperatingSystem.IsMacOS()) text["menu.view.debug"] = ("Debug", "Menu: View", "A submenu's name (only with --debug, for developers)");
        else text["menu.developer"] = ("Developer", "Menu bar (Mac, with --debug, for developers)", "A menu's name");
        text["command.file.exit.quit"] = ("_Quit", "Menu: File", Mnemonic("Menu item; Mac and Linux (Windows has command.file.exit)", "_Quit"));
        if (!OperatingSystem.IsWindows()) text["command.file.exit"] = ("E_xit", "Menu: File", Mnemonic("Menu item; Windows (Mac and Linux have command.file.exit.quit)", "E_xit"));
        return text;

        static string Mnemonic(string notes, string title) => title.Contains('_') ? notes + "; " + accessKey : notes;
    }

    private static string? Asked(string key) => Strings.Asked.TryGetValue(key, out var text) ? text : null;

    [Test]
    public void TheBuiltInEnglish_HasTheCodesText()
    {
        var pack = Read(Strings.SourceLanguage);
        var context = Context.Read(LangFolder());
        var wrong = new List<string>();
        foreach (var (key, (text, where, notes)) in CodeText())
        {
            if (pack.Strings.TryGetValue(key, out var packed) && packed == text) continue;
            wrong.Add($"{key}: code \"{text}\", en-GB \"{packed}\"");
            pack.Strings[key] = text;
            context.Rows[key] = new Context.Row(key, text, where, notes);
        }
        if (Writing)
        {
            Write(pack);
            context.Write(LangFolder(), pack);
            return;
        }
        wrong.ShouldBeEmpty("Run the tests with TRIZBORT_WRITE_LANG=1 to update lang/en-GB.json");
    }

    [Test]
    public void EveryXamlKey_IsInTheBuiltInEnglish()
    {
        var pack = Read(Strings.SourceLanguage);
        var src = Path.Combine(Path.GetDirectoryName(LangFolder())!, "src", "Trizbort.Avalonia");
        var missing = Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories)
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"\{l:T ([\w.]+)\}").Select(m => $"{Path.GetFileName(file)}: {m.Groups[1].Value}"))
            .Where(entry => !pack.Strings.ContainsKey(entry.Split(": ")[1]))
            .ToList();
        missing.ShouldBeEmpty("Add the text to lang/en-GB.json (scripts/localise-xaml.py does it)");
    }

    [Test]
    public void EveryPieceOfText_HasItsContext()
    {
        CodeText();
        var pack = Read(Strings.SourceLanguage);
        var context = Context.Read(LangFolder());
        var stale = context.Rows.Keys.Where(key => !pack.Strings.ContainsKey(key)).ToList();
        var missing = pack.Strings.Keys.Where(key => !context.Rows.ContainsKey(key)).ToList();
        var english = context.Rows.Values.Where(row => pack.Strings.TryGetValue(row.Key, out var text) && text != row.English)
            .Select(row => row.Key).ToList();
        if (Writing)
        {
            foreach (var key in stale) context.Rows.Remove(key);
            foreach (var key in missing) context.Rows[key] = new Context.Row(key, pack.Strings[key], string.Empty, string.Empty);
            context.Write(LangFolder(), pack);
            return;
        }
        stale.ShouldBeEmpty("lang/context.csv has rows for text that's gone");
        missing.ShouldBeEmpty("lang/context.csv needs a row for each piece of text");
        english.ShouldBeEmpty("lang/context.csv's English column is out of date (TRIZBORT_WRITE_LANG=1 updates it)");
    }

    [Test]
    public void TheBuiltInEnglish_HasNoTextTheAppDoesntUse()
    {
        CodeText();
        var pack = Read(Strings.SourceLanguage);
        var src = Path.Combine(Path.GetDirectoryName(LangFolder())!, "src", "Trizbort.Avalonia");
        var xaml = Directory.EnumerateFiles(src, "*.axaml", SearchOption.AllDirectories)
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), @"\{l:T ([\w.]+)\}").Select(m => m.Groups[1].Value))
            .ToHashSet();
        var code = Directory.EnumerateFiles(Path.GetDirectoryName(src)!, "*.cs", SearchOption.AllDirectories)
            .Where(file => !file.Contains("Tests"))
            .SelectMany(file => Regex.Matches(File.ReadAllText(file), "\"([a-z][\\w]*\\.[\\w.]+)\"").Select(m => m.Groups[1].Value))
            .ToHashSet();
        var known = CodeText().Keys.ToHashSet();
        var unused = pack.Strings.Keys.Where(key => !xaml.Contains(key) && !code.Contains(key) && !known.Contains(key)).ToList();
        if (Writing && unused.Count > 0)
        {
            foreach (var key in unused) pack.Strings.Remove(key);
            Write(pack);
            return;
        }
        unused.ShouldBeEmpty("lang/en-GB.json has text nothing uses");
    }

    [Test]
    public void TheUsEnglish_HasEverythingTheBuiltInHas_InAmericanSpelling()
    {
        var uk = Read(Strings.SourceLanguage);
        var us = Read("en-US");
        us.Language.ShouldBe("en-US");
        var missing = uk.Strings.Keys.Where(key => !us.Strings.ContainsKey(key)).ToList();
        var extra = us.Strings.Keys.Where(key => !uk.Strings.ContainsKey(key)).ToList();
        if (Writing)
        {
            foreach (var key in missing) us.Strings[key] = AmericanSpelling.Of(uk.Strings[key]);
            foreach (var key in extra) us.Strings.Remove(key);
            Write(us);
            return;
        }
        missing.ShouldBeEmpty("en-US.json is missing text (TRIZBORT_WRITE_LANG=1 adds it)");
        extra.ShouldBeEmpty("en-US.json has text en-GB.json doesn't");
        us.Strings.Where(pair => AmericanSpelling.Of(pair.Value) != pair.Value).Select(pair => pair.Key)
            .ShouldBeEmpty("British spelling in en-US.json");
    }

    [Test]
    public void EveryPack_KeepsTheBlanksAndOneAccessKey()
    {
        var uk = Read(Strings.SourceLanguage);
        foreach (var file in Directory.EnumerateFiles(LangFolder(), "*.json").Where(f => !f.EndsWith("languages.json")))
        {
            var pack = LanguagePack.Parse(File.ReadAllText(file));
            Strings.Available.Select(l => l.Code).ShouldContain(pack.Language, $"{Path.GetFileName(file)} isn't in languages.json");
            foreach (var (key, text) in pack.Strings)
            {
                if (!uk.Strings.TryGetValue(key, out var english)) continue;
                Blanks(text).ShouldBe(Blanks(english), $"{pack.Language} {key}: the {{0}} blanks");
                text.Count(c => c == '_').ShouldBeLessThanOrEqualTo(1, $"{pack.Language} {key}: one access key at most");
            }
        }

        static string Blanks(string text) => string.Join(",", Regex.Matches(text, @"\{\d+\}").Select(m => m.Value).Order());
    }

    [Test]
    public void AmericanSpelling_ChangesTheWordsOnly()
    {
        AmericanSpelling.Of("Map _Colours").ShouldBe("Map _Colors");
        AmericanSpelling.Of("Co_lour").ShouldBe("Co_lor");
        AmericanSpelling.Of("Centre the map; it's centred").ShouldBe("Center the map; it's centered");
        AmericanSpelling.Of("Grey, customised, initialise").ShouldBe("Gray, customized, initialize");
        AmericanSpelling.Of("Cancelled, labelled, cancellation").ShouldBe("Canceled, labeled, cancellation");
        AmericanSpelling.Of("Your hour, four tours").ShouldBe("Your hour, four tours");
        AmericanSpelling.Of("Minimise, behaviour, favourite, licence").ShouldBe("Minimize, behavior, favorite, license");
        AmericanSpelling.Of("Centre, centres, analyse").ShouldBe("Center, centers, analyze");
    }

    [Test]
    public void APack_ReplacesTheTextItHas_AndTheRestStaysEnglish()
    {
        var before = Strings.Language;
        try
        {
            var pack = new LanguagePack { Language = "xx", Name = "Test", EnglishName = "Test" };
            pack.Strings["common.ok"] = "Yes";
            Strings.Use(pack);
            Strings.Language.ShouldBe("xx");
            Strings.Get("common.ok", "OK").ShouldBe("Yes");
            Strings.Get("common.cancel", "Cancel").ShouldBe("Cancel");
            Strings.Get("no.such.key", "Code's own").ShouldBe("Code's own");
            CommandCatalogue.Localise(new EditorCommand { Id = "x", Title = "T" }).Title.ShouldBe("T");
        }
        finally
        {
            Strings.Use(null);
        }
        Strings.Language.ShouldBe(before);
        Strings.Get("common.ok").ShouldBe("OK");
    }

    [Test]
    public void APack_RoundTrips_AndTheDownloadAddressesAreThisVersionsThenTheRepositorys()
    {
        var pack = new LanguagePack { Language = "fr", Name = "Français", EnglishName = "French", AppVersion = "1.2.3" };
        pack.Strings["b"] = "B";
        pack.Strings["a"] = "A";
        var json = pack.ToJson();
        json.IndexOf("\"a\"", StringComparison.Ordinal).ShouldBeLessThan(json.IndexOf("\"b\"", StringComparison.Ordinal));
        var again = LanguagePack.Parse(json);
        again.Name.ShouldBe("Français");
        again.AppVersion.ShouldBe("1.2.3");
        again.Strings["a"].ShouldBe("A");
        Should.Throw<FormatException>(() => LanguagePack.Parse("{\"strings\":{}}"));
        Should.Throw<FormatException>(() => LanguagePack.Parse("not json"));

        LanguagePacks.AddressesFor("en-US", "0.17.0-beta+abc123").ShouldBe(new[]
        {
            "https://github.com/leeoades/trizbort/releases/download/recast-v0.17.0-beta/lang-en-US.json",
            "https://raw.githubusercontent.com/leeoades/trizbort/master/lang/en-US.json"
        });
    }

    [Test]
    public async Task ChoosingALanguage_DownloadsItsPack_AndOkUsesItFromTheNextStart()
    {
        var folder = Path.Combine(Path.GetTempPath(), "trizbort-lang-" + Guid.NewGuid().ToString("N"));
        var config = AppPaths.OverrideConfigFolder;
        var language = ApplicationSettingsController.AppSettings.Language;
        AppPaths.OverrideConfigFolder = folder;
        try
        {
            var viewModel = new AppSettingsViewModel();
            viewModel.Initialize();
            viewModel.SelectedLanguage!.Code.ShouldBe(Strings.SourceLanguage);
            var asked = new List<string>();
            var fail = true;
            viewModel.DownloadLanguage = code =>
            {
                asked.Add(code);
                if (fail) throw new HttpRequestException("404 Not Found");
                var pack = Read(code);
                pack.AppVersion = typeof(AppSettingsViewModel).Assembly
                    .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
                    .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().First().InformationalVersion.Split('+')[0];
                LanguagePacks.Save(pack);
                return Task.FromResult(pack);
            };
            var us = viewModel.Languages.Single(l => l.Code == "en-US");

            // offline: says so, offers Try Again, and OK keeps the language you had
            ApplicationSettingsController.AppSettings.Language = Strings.SourceLanguage;
            viewModel.SelectedLanguage = us;
            await viewModel.LanguageDownload;
            viewModel.LanguageStatus.ShouldContain("Couldn't download English (US) (404 Not Found)");
            viewModel.CanRetryLanguage.ShouldBeTrue();
            viewModel.LanguageReady.ShouldBeFalse();
            viewModel.ApplyToSettings();
            ApplicationSettingsController.AppSettings.Language.ShouldBe(Strings.SourceLanguage);

            fail = false;
            await viewModel.RetryLanguageCommand.ExecuteAsync(null);
            asked.ShouldBe(new[] { "en-US", "en-US" });
            viewModel.CanRetryLanguage.ShouldBeFalse();
            viewModel.LanguageStatus.ShouldBe("Recast will be in English (US) the next time it starts.");
            viewModel.LanguageReady.ShouldBeTrue();
            File.Exists(LanguagePacks.PathOf("en-US")).ShouldBeTrue();

            // already here (for this version): not downloaded again
            viewModel.SelectedLanguage = viewModel.Languages[0];
            await viewModel.LanguageDownload;
            viewModel.LanguageStatus.ShouldBeEmpty("English (UK) is what's in use");
            viewModel.SelectedLanguage = us;
            await viewModel.LanguageDownload;
            asked.Count.ShouldBe(2);

            viewModel.ApplyToSettings();
            ApplicationSettingsController.AppSettings.Language.ShouldBe("en-US");

            // at the next start
            LanguagePacks.UseChosen("en-US", "0.0.0", out var used).ShouldBeTrue("a pack for another version is fetched again");
            used!.Strings["common.ok"].ShouldBe("OK");

            // a translator's own pack, put in the Languages folder by hand: listed, and left as it is
            var own = new LanguagePack { Language = "xx", Name = "Mine", EnglishName = "Mine" };
            own.Strings["common.ok"] = "Yes";
            File.WriteAllText(LanguagePacks.PathOf("xx"), own.ToJson());
            LanguagePacks.Choices().ShouldContain(l => l.Code == "xx" && l.Name == "Mine");
            LanguagePacks.UseChosen("xx", "9.9.9", out var mine).ShouldBeFalse("it isn't replaced by a download");
            Strings.Get("common.ok").ShouldBe("Yes");
            mine!.Language.ShouldBe("xx");
        }
        finally
        {
            Strings.Use(null);
            AppPaths.OverrideConfigFolder = config;
            ApplicationSettingsController.AppSettings.Language = language;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }
    }

    /// <summary>lang/context.csv: key, English, where it's shown, notes for translators.</summary>
    private sealed class Context
    {
        public sealed record Row(string Key, string English, string Where, string Notes);

        public SortedDictionary<string, Row> Rows { get; } = new(StringComparer.Ordinal);

        public static Context Read(string folder)
        {
            var context = new Context();
            var path = Path.Combine(folder, "context.csv");
            if (!File.Exists(path)) return context;
            foreach (var fields in Parse(File.ReadAllText(path, Encoding.UTF8)).Skip(1))
            {
                if (fields.Count < 4) continue;
                context.Rows[fields[0]] = new Row(fields[0], fields[1], fields[2], fields[3]);
            }
            return context;
        }

        public void Write(string folder, LanguagePack english)
        {
            var text = new StringBuilder("key,english,where,notes\n");
            foreach (var row in Rows.Values)
            {
                var current = english.Strings.TryGetValue(row.Key, out var t) ? t : row.English;
                text.Append(string.Join(",", new[] { row.Key, current, row.Where, row.Notes }.Select(Quote))).Append('\n');
            }
            File.WriteAllText(Path.Combine(folder, "context.csv"), text.ToString(), new UTF8Encoding(false));
        }

        private static string Quote(string field) =>
            field.IndexOfAny(new[] { ',', '"', '\n', '\r' }) >= 0 ? "\"" + field.Replace("\"", "\"\"") + "\"" : field;

        private static IEnumerable<List<string>> Parse(string text)
        {
            var row = new List<string>();
            var field = new StringBuilder();
            var quoted = false;
            for (var i = 0; i < text.Length; i++)
            {
                var c = text[i];
                if (quoted)
                {
                    if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                    else if (c == '"') quoted = false;
                    else field.Append(c);
                }
                else if (c == '"') quoted = true;
                else if (c == ',') { row.Add(field.ToString()); field.Clear(); }
                else if (c == '\n')
                {
                    row.Add(field.ToString().TrimEnd('\r'));
                    field.Clear();
                    yield return row;
                    row = new List<string>();
                }
                else field.Append(c);
            }
            if (field.Length > 0 || row.Count > 0)
            {
                row.Add(field.ToString());
                yield return row;
            }
        }
    }
}

/// <summary>British spelling to American, for the en-US pack: whole words only, keeping case and the access key.</summary>
internal static class AmericanSpelling
{
    private static readonly (Regex Pattern, string Replacement)[] Rules =
    {
        (new Regex(@"\b(col|behavi|fav|neighb|hon|flav|arm|harb|lab|rum|hum|vap)our", RegexOptions.IgnoreCase), "$1or"),
        (new Regex(@"\bcentre(s?)\b", RegexOptions.IgnoreCase), "center$1"),
        (new Regex(@"\bcentr(ed|ing)\b", RegexOptions.IgnoreCase), "center$1"),
        (new Regex(@"\banalys(e|es|ed|ing)\b", RegexOptions.IgnoreCase), "analyz$1"),
        (new Regex(@"\bgrey", RegexOptions.IgnoreCase), "gray"),
        (new Regex(@"\blicence", RegexOptions.IgnoreCase), "license"),
        (new Regex(@"\bcatalogue", RegexOptions.IgnoreCase), "catalog"),
        (new Regex(@"\bdialogue", RegexOptions.IgnoreCase), "dialog"),
        (new Regex(@"\b(cancel|travel|label|model|level|signal|total|channel|tunnel)l(ed|ing|er|ers)\b", RegexOptions.IgnoreCase), "$1$2"),
        (new Regex(@"\b(real|organ|recogn|custom|minim|maxim|initial|normal|optim|visual|synchron|priorit|summar|categor|author|final|local|standard|capital|serial|emphas|apolog|memor|util|special|color)is(e|es|ed|ing|ation|ations|er|ers)\b", RegexOptions.IgnoreCase), "$1iz$2")
    };

    public static string Of(string text)
    {
        var mnemonic = text.IndexOf('_');
        var plain = mnemonic >= 0 ? text.Remove(mnemonic, 1) : text;
        foreach (var (pattern, replacement) in Rules)
        {
            plain = pattern.Replace(plain, match => KeepCase(match.Value, match.Result(replacement)));
        }
        if (mnemonic < 0) return plain;
        return plain.Insert(Math.Min(mnemonic, plain.Length), "_");
    }

    /// <summary>"Centre" becomes "Center", "CENTRE" "CENTER".</summary>
    private static string KeepCase(string original, string replaced)
    {
        if (original.ToUpperInvariant() == original && original.Length > 1) return replaced.ToUpperInvariant();
        var result = replaced.ToLowerInvariant();
        return char.IsUpper(original[0]) ? char.ToUpperInvariant(result[0]) + result.Substring(1) : result;
    }
}
