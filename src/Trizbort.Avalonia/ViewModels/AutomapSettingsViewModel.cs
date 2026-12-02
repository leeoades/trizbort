using System.Net.Http;
using Trizbort.Avalonia.GameLanguages;
using Trizbort.Avalonia.Localisation;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Trizbort.Automap;
using Trizbort.Avalonia.Services;

namespace Trizbort.Avalonia.ViewModels;

public partial class AutomapSettingsViewModel : ViewModelBase
{
    private readonly IStorageService _storageService;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(IsFileNameMissing))]
    private string _fileName = string.Empty;

    public bool CanStart => WhileRunning || (!string.IsNullOrWhiteSpace(FileName) && GameLanguageReady);

    /// <summary>True while no transcript file is chosen (Start is disabled); drives the visible reason.</summary>
    public bool IsFileNameMissing => !WhileRunning && string.IsNullOrWhiteSpace(FileName);

    /// <summary>
    ///     Opened from the automap panel while automap runs: only the options that can change part way through show,
    ///     and OK applies them from the next move.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(IsFileNameMissing))]
    [NotifyPropertyChangedFor(nameof(IsStarting))]
    [NotifyPropertyChangedFor(nameof(ShowSingleStep))]
    [NotifyPropertyChangedFor(nameof(OkText))]
    [NotifyPropertyChangedFor(nameof(Title))]
    [NotifyPropertyChangedFor(nameof(Hint))]
    private bool _whileRunning;

    /// <summary>Starting automap: the transcript and how to start show.</summary>
    public bool IsStarting => !WhileRunning;

    public bool ShowSingleStep => IsDebugEnabled && IsStarting;

    public string OkText => WhileRunning ? "OK" : Strings.Get("automapSettings.startAutomapping", "Start Auto_mapping");

    public string Title => WhileRunning ? Strings.Get("automapSettings.automapSettings", "Automap Settings") : Strings.Get("automapSettings.automapping", "Automapping");

    public string Hint => WhileRunning
        ? Strings.Get("automapSettings.changesTakeEffectFromThe", "Changes take effect from the next move, and are kept for the next time you automap.")
        : Strings.Get("automapSettings.trizbortCanAutomaticallyGenerateA", "Trizbort can automatically generate a map from a transcript of a game, even while the game is in progress.");

    [ObservableProperty]
    private bool _continueTranscript;

    [ObservableProperty]
    private bool _assumeTwoWayConnections = true;

    [ObservableProperty]
    private bool _guessExits = true;

    [ObservableProperty]
    private bool _autoTidy = true;

    // Not in the dialog (Lee, 23 Nov 2026), kept as they were: the game screen is shown or hidden from the automap panel;
    // how joins' directions are drawn is the map's Direction words setting; and rooms with the same name are always told
    // apart by their descriptions too, asking when they can't be (Don't Ask Again, in Which room does it mean?, lasts
    // the run it's chosen in).
    private bool _abbreviateDirections = true;
    private bool _bestGuessWhichRoom;
    private bool _loadingGameLanguage;
    private int _gameLanguageDownloadAttempt;

    /// <summary>Start paused, and play the transcript a move at a time from the automap bar.</summary>
    [ObservableProperty]
    private bool _moveByMove;

    [ObservableProperty]
    private string _addObjectCommand = "tb see";

    [ObservableProperty]
    private string _addRegionCommand = "tb region";

    /// <summary>Step through the transcript with F11 instead of running freely. Debug only.</summary>
    [ObservableProperty]
    private bool _singleStep;

    public IReadOnlyList<AutomapLanguageInfo> GameLanguages { get; } = GameLanguagePacks.Choices();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(GameLanguageReady))]
    [NotifyPropertyChangedFor(nameof(CanStart))]
    [NotifyPropertyChangedFor(nameof(IsFileNameMissing))]
    private AutomapLanguageInfo? _selectedGameLanguage;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasGameLanguageStatus))]
    private string _gameLanguageStatus = string.Empty;

    public bool HasGameLanguageStatus => GameLanguageStatus.Length > 0;

    [ObservableProperty]
    private bool _canRetryGameLanguage;

    public Func<string, Task<AutomapLanguagePack>> DownloadGameLanguage { get; set; } =
        code => GameLanguagePacks.DownloadAsync(code, AppVersion);

    public Task GameLanguageDownload { get; private set; } = Task.CompletedTask;

    public bool GameLanguageReady => SelectedGameLanguage is { } language &&
                                     GameLanguagePacks.Installed(language.Code) is not null;

    /// <summary>True when started with <c>--debug</c>; the single-step option is hidden otherwise.</summary>
    public bool IsDebugEnabled { get; set; } = AppOptions.Debug;

    public AutomapSettingsViewModel(IStorageService storageService)
    {
        _storageService = storageService;
    }

    public void Initialize(AutomapSettings settings)
    {
        FileName = settings.FileName ?? string.Empty;
        ContinueTranscript = settings.ContinueTranscript;
        SingleStep = IsDebugEnabled && settings.SingleStep;
        AssumeTwoWayConnections = settings.AssumeTwoWayConnections;
        GuessExits = settings.GuessExits;
        AutoTidy = settings.AutoTidy;
        _bestGuessWhichRoom = settings.BestGuessWhichRoom;
        _abbreviateDirections = settings.AbbreviateDirections;
        MoveByMove = settings.MoveByMove;
        AddObjectCommand = string.IsNullOrEmpty(settings.AddObjectCommand) ? "tb see" : settings.AddObjectCommand;
        AddRegionCommand = string.IsNullOrEmpty(settings.AddRegionCommand) ? "tb region" : settings.AddRegionCommand;
        _loadingGameLanguage = true;
        SelectedGameLanguage = GameLanguages.FirstOrDefault(language => language.Code == settings.GameLanguage)
                               ?? GameLanguages.FirstOrDefault(language => language.Code == AutomapLanguagePack.English.Language);
        GameLanguageStatus = string.Empty;
        CanRetryGameLanguage = false;
        _loadingGameLanguage = false;
        if (SelectedGameLanguage is { } language)
            GameLanguageDownload = PrepareGameLanguageAsync(language);
    }

    [RelayCommand]
    public async Task BrowseTranscriptAsync(TopLevel? topLevel)
    {
        var path = await _storageService.OpenTranscriptFileAsync(topLevel, FileName);
        if (!string.IsNullOrWhiteSpace(path))
        {
            FileName = path;
        }
    }

    public AutomapSettings GetSettings()
    {
        var settings = AutomapSettings.Default;
        settings.FileName = FileName?.Trim() ?? string.Empty;
        settings.SingleStep = IsDebugEnabled && SingleStep;
        settings.VerboseTranscript = true;
        settings.GuessExits = GuessExits;
        settings.AutoTidy = AutoTidy;
        // a new run asks again; part way through, Don't Ask Again stays as it was chosen
        settings.BestGuessWhichRoom = WhileRunning && _bestGuessWhichRoom;
        settings.AbbreviateDirections = _abbreviateDirections;
        settings.MoveByMove = MoveByMove;
        settings.AddObjectCommand = string.IsNullOrEmpty(AddObjectCommand) ? AutomapSettings.Default.AddObjectCommand : AddObjectCommand;
        settings.AddRegionCommand = string.IsNullOrEmpty(AddRegionCommand) ? AutomapSettings.Default.AddRegionCommand : AddRegionCommand;
        settings.GameLanguage = SelectedGameLanguage?.Code ?? AutomapLanguagePack.English.Language;
        settings.ContinueTranscript = ContinueTranscript;
        settings.AssumeTwoWayConnections = AssumeTwoWayConnections;
        return settings;
    }

    partial void OnSelectedGameLanguageChanged(AutomapLanguageInfo? value)
    {
        if (_loadingGameLanguage || value == null) return;
        GameLanguageDownload = PrepareGameLanguageAsync(value);
    }

    [RelayCommand]
    private Task RetryGameLanguageAsync()
    {
        return GameLanguageDownload = SelectedGameLanguage is { } language
            ? PrepareGameLanguageAsync(language)
            : Task.CompletedTask;
    }

    private async Task PrepareGameLanguageAsync(AutomapLanguageInfo language)
    {
        var attempt = ++_gameLanguageDownloadAttempt;
        CanRetryGameLanguage = false;
        var installed = GameLanguagePacks.Installed(language.Code);
        var didDownload = installed == null || GameLanguagePacks.NeedsDownload(installed);
        if (didDownload)
        {
            GameLanguageStatus = string.Format(
                Strings.Get("automapSettings.gameLanguageDownloading", "Downloading {0} game language…"),
                language.Display);
            try
            {
                await DownloadGameLanguage(language.Code);
            }
            catch (Exception e) when (e is HttpRequestException or TaskCanceledException or FormatException or IOException
                                          or UnauthorizedAccessException)
            {
                if (attempt != _gameLanguageDownloadAttempt) return;
                if (installed == null)
                {
                    GameLanguageStatus = string.Format(
                        Strings.Get("automapSettings.gameLanguageDownloadFailed",
                            "Couldn't download the {0} game language ({1}). Check you're online, then try again."),
                        language.Display, e.Message);
                    CanRetryGameLanguage = true;
                    OnPropertyChanged(nameof(GameLanguageReady));
                    OnPropertyChanged(nameof(CanStart));
                    OnPropertyChanged(nameof(IsFileNameMissing));
                    return;
                }
            }

            if (attempt != _gameLanguageDownloadAttempt) return;
        }

        GameLanguageStatus = didDownload
            ? string.Format(
                Strings.Get("automapSettings.gameLanguageReady", "The {0} game language is ready."),
                language.Display)
            : string.Empty;
        OnPropertyChanged(nameof(GameLanguageReady));
        OnPropertyChanged(nameof(CanStart));
        OnPropertyChanged(nameof(IsFileNameMissing));
    }

    private static string AppVersion =>
        (typeof(AutomapSettingsViewModel).Assembly
             .GetCustomAttributes(typeof(System.Reflection.AssemblyInformationalVersionAttribute), false)
             .OfType<System.Reflection.AssemblyInformationalVersionAttribute>().FirstOrDefault()?.InformationalVersion
         ?? "0").Split('+')[0];
}
