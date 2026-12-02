using System.Net.Http;
using System.Text;
using Trizbort.Automap;
using Trizbort.Domain.AppSettings;

namespace Trizbort.Avalonia.GameLanguages;

public static class GameLanguagePacks
{
    public const string FolderName = "GameLanguages";
    public const string Repository = "leeoades/trizbort";

    private static readonly Lazy<HttpClient> _http = new(() =>
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("TrizbortRecast/" + Version);
        return client;
    });

    public static string Folder => Path.Combine(AppPaths.ConfigFolder, FolderName);

    public static string PathOf(string code)
    {
        if (!IsSafeCode(code)) throw new ArgumentException("Invalid game language code.", nameof(code));
        return Path.Combine(Folder, code + ".json");
    }

    public static IReadOnlyList<AutomapLanguageInfo> Choices()
    {
        var list = new List<AutomapLanguageInfo>(AutomapLanguagePack.AvailableLanguages);
        try
        {
            if (!Directory.Exists(Folder)) return list;
            foreach (var file in Directory.EnumerateFiles(Folder, "*.json"))
            {
                var code = Path.GetFileNameWithoutExtension(file);
                if (!IsSafeCode(code) || list.Any(language => language.Code == code) ||
                    Installed(code) is not { } pack) continue;
                list.Add(new AutomapLanguageInfo(code, pack.Name, pack.EnglishName));
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            // The built-in catalog remains available.
        }

        return list;
    }

    public static AutomapLanguagePack? Installed(string code)
    {
        if (string.IsNullOrEmpty(code)) return null;
        if (code == AutomapLanguagePack.English.Language) return AutomapLanguagePack.English;
        if (!IsSafeCode(code)) return null;
        try
        {
            var path = PathOf(code);
            if (!File.Exists(path)) return null;
            var pack = AutomapLanguagePack.Parse(File.ReadAllText(path, Encoding.UTF8));
            return pack.Language == code ? pack : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or FormatException or ArgumentException)
        {
            return null;
        }
    }

    public static void Save(AutomapLanguagePack pack)
    {
        Directory.CreateDirectory(Folder);
        var path = PathOf(pack.Language);
        var temporary = path + ".download";
        File.WriteAllText(temporary, pack.ToJson(), new UTF8Encoding(false));
        File.Move(temporary, path, true);
    }

    public static IReadOnlyList<string> AddressesFor(string code, string appVersion)
    {
        if (!IsSafeCode(code)) throw new ArgumentException("Invalid game language code.", nameof(code));
        var addresses = new List<string>();
        var version = (appVersion ?? string.Empty).Split('+')[0];
        if (version.Length > 0)
            addresses.Add($"https://github.com/{Repository}/releases/download/recast-v{version}/game-language-{code}.json");
        addresses.Add($"https://raw.githubusercontent.com/{Repository}/master/game-languages/{code}.json");
        return addresses;
    }

    public static async Task<AutomapLanguagePack> DownloadAsync(string code, string appVersion,
        CancellationToken cancel = default)
    {
        Exception? last = null;
        foreach (var address in AddressesFor(code, appVersion))
        {
            try
            {
                using var response = await _http.Value.GetAsync(address, cancel).ConfigureAwait(false);
                if (!response.IsSuccessStatusCode)
                {
                    last = new HttpRequestException($"{(int)response.StatusCode} {response.ReasonPhrase}");
                    continue;
                }

                var json = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(false);
                var pack = AutomapLanguagePack.Parse(json);
                if (pack.Language != code)
                    throw new FormatException($"The pack downloaded is for {pack.Language}, not {code}.");
                pack.AppVersion = Version;
                Save(pack);
                return pack;
            }
            catch (HttpRequestException e)
            {
                last = e;
            }
        }

        throw last ?? new HttpRequestException("No address to download from.");
    }

    public static bool NeedsDownload(AutomapLanguagePack pack)
    {
        return pack.Language != AutomapLanguagePack.English.Language &&
               pack.AppVersion != null && pack.AppVersion != Version;
    }

    private static bool IsSafeCode(string? code) =>
        !string.IsNullOrEmpty(code) && code.All(character =>
            character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '-');

    private static string Version =>
        (typeof(GameLanguagePacks).Assembly
             .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
             .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion
         ?? "0").Split('+')[0];

}
