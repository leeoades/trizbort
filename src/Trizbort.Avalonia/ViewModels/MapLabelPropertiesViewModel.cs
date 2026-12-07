using Trizbort.Avalonia.Localisation;
using System.Collections.ObjectModel;
using System.Drawing;
using CommunityToolkit.Mvvm.ComponentModel;
using Trizbort.Domain.Application;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Enums;
using Trizbort.Domain.Misc;
using Trizbort.Setup;

namespace Trizbort.Avalonia.ViewModels;

public partial class MapLabelPropertiesViewModel : ViewModelBase
{
    [ObservableProperty]
    private string _text = string.Empty;

    /// <summary>
    ///   A note: the text is Markdown (headings, bold, lists, tables, and links to rooms). Otherwise a label, one line of
    ///   plain text. Set by what was added (Add Label or Add Note), not changed here (Lee, 4 Dec 2026).
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLabel), nameof(Kind))]
    private bool _markdown;

    /// <summary>A one-line label, not a note.</summary>
    public bool IsLabel => !Markdown;

    public LabelKind Kind => Markdown ? LabelKind.Note : LabelKind.Label;

    /// <summary>The styles of its kind to choose from, in order, each showing this label's text.</summary>
    public ObservableCollection<LabelStyleOption> StyleOptions { get; } = new();

    [ObservableProperty]
    private LabelStyleOption? _selectedStyle;

    /// <summary>The look of the chosen style, for the preview.</summary>
    [ObservableProperty]
    private ResolvedLabelStyle? _look;

    /// <summary>The text each style shows: a label's one line, or a note's first lines, Markdown and all.</summary>
    public string PreviewText
    {
        get
        {
            var text = (Text ?? string.Empty).Replace("\r", "");
            if (Markdown)
            {
                var lines = text.Split('\n').Take(4);
                var shown = string.Join("\n", lines).Trim();
                return shown.Length > 0 ? shown : Strings.Get("labelProperties.aNoteInThisStyle", "A note in this style");
            }

            var line = text.Split('\n').Select(l => l.Trim()).FirstOrDefault(l => l.Length > 0);
            return line ?? Strings.Get("labelProperties.aLabelInThisStyle", "A label in this style");
        }
    }

    partial void OnTextChanged(string value)
    {
        OnPropertyChanged(nameof(PreviewText));
        ShowStylePreviews();
    }

    partial void OnMarkdownChanged(bool value)
    {
        OnPropertyChanged(nameof(PreviewText));
        ShowStylePreviews();
    }

    /// <summary>Each style's item shows this label's text as it would look in that style.</summary>
    private void ShowStylePreviews()
    {
        var sample = PreviewText;
        foreach (var option in StyleOptions)
        {
            option.Look = LabelStyles.Resolve(option.Id);
            option.Sample = sample;
            option.Markdown = Markdown;
        }
    }

    /// <summary>
    ///   Opens the styles in Map Theme (Notes or Labels), at this style; true when they may have changed. Set by the
    ///   dialog service.
    /// </summary>
    public Func<string, LabelKind, Task<bool>>? EditStyles { get; set; }

    partial void OnSelectedStyleChanged(LabelStyleOption? value) => ShowLook();

    /// <summary>The chosen style's look, for the preview.</summary>
    private void ShowLook()
    {
        Look = LabelStyles.Resolve(SelectedStyle?.Id ?? LabelStyles.Current.First(Kind).Id);
        ShowStylePreviews();
    }

    /// <summary>The styles in Map Theme, at this label's style; its styles listed again afterwards.</summary>
    [CommunityToolkit.Mvvm.Input.RelayCommand]
    private async Task OpenStyleEditor()
    {
        if (EditStyles == null) return;
        var id = SelectedStyle?.Id ?? LabelStyles.Current.First(Kind).Id;
        if (!await EditStyles(id, Kind)) return;
        LoadStyleOptions(id);
        ShowLook();
    }

    private void LoadStyleOptions(string selectedId)
    {
        StyleOptions.Clear();
        foreach (var style in LabelStyles.Current.OfKind(Kind).ToList())
            StyleOptions.Add(new LabelStyleOption(style.Id, style.Name, 0) { Markdown = Markdown });
        SelectedStyle = StyleOptions.FirstOrDefault(option => option.Id == selectedId) ?? StyleOptions.FirstOrDefault();
    }

    // Add Link: the rooms or the objects of the map, alphabetically, narrowed by what's typed in the search; a room
    // clicked on the map is chosen in the list. Lee, 22 Nov 2026.

    private Project? _project;

    /// <summary>The Add Link panel is open, beside the text.</summary>
    [ObservableProperty]
    private bool _linkPanelOpen;

    /// <summary>Objects listed, rather than rooms.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LinkToRooms))]
    private bool _linkToObjects;

    /// <summary>What's typed in the panel's search.</summary>
    [ObservableProperty]
    private string _linkSearch = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasLinkChoice))]
    private MarkdownLinkChoice? _selectedLinkChoice;

    /// <summary>Rooms listed, rather than objects.</summary>
    public bool LinkToRooms
    {
        get => !LinkToObjects;
        set => LinkToObjects = !value;
    }

    public bool HasLinkChoice => SelectedLinkChoice != null;

    /// <summary>The rooms or objects matching the search, alphabetically.</summary>
    public ObservableCollection<MarkdownLinkChoice> LinkChoices { get; } = new();

    partial void OnLinkToObjectsChanged(bool value) => RefreshLinkChoices();

    partial void OnLinkSearchChanged(string value) => RefreshLinkChoices();

    partial void OnLinkPanelOpenChanged(bool value)
    {
        if (value) RefreshLinkChoices();
    }

    private void RefreshLinkChoices()
    {
        var project = _project ?? Project.Current;
        var all = LinkToObjects ? MarkdownEditing.Objects(project) : MarkdownEditing.Rooms(project);
        var chosen = SelectedLinkChoice;
        LinkChoices.Clear();
        foreach (var choice in MarkdownEditing.Matching(all, LinkSearch)) LinkChoices.Add(choice);
        SelectedLinkChoice = LinkChoices.FirstOrDefault(choice => choice == chosen) ?? LinkChoices.FirstOrDefault();
    }

    /// <summary>A room clicked on the map, while the panel is open: chosen in the list of rooms.</summary>
    public void ChooseRoomOnMap(Room room)
    {
        if (!LinkPanelOpen) return;
        LinkToObjects = false;
        LinkSearch = string.Empty;
        RefreshLinkChoices();
        SelectedLinkChoice = LinkChoices.FirstOrDefault(choice => choice.Room == room) ?? SelectedLinkChoice;
    }

    /// <summary>
    ///   The link to put in for the room or object chosen; what's selected in the text is kept as the words shown,
    ///   [[Room|selected words]], whether it's a room or an object (which links to its room).
    /// </summary>
    public string? LinkFor(string selected)
    {
        if (SelectedLinkChoice is not { } choice) return null;
        // selected words become the link's words, for a room or an object's room (Lee, 26 Nov 2026)
        if (string.IsNullOrWhiteSpace(selected) || selected.Contains('\n')) return choice.Markdown;
        return MarkdownEditing.RoomLink(_project ?? Project.Current, choice.Room, selected);
    }

    public void Initialize(MapLabel label)
    {
        _project = label.Project ?? Project.Current;
        Text = label.Text ?? string.Empty;
        Markdown = label.Markdown;
        LoadStyleOptions(label.Style.Id);
        ShowLook();
    }

    public void ApplyTo(MapLabel label)
    {
        // a label is one line
        label.Text = Markdown ? Text : (Text ?? string.Empty).Replace("\r", "").Replace("\n", " ").Trim();
        label.Markdown = Markdown;
        label.StyleId = SelectedStyle?.Id ?? LabelStyles.Current.First(Kind).Id;
    }
}

/// <summary>A label or note style in a list, with a preview of it.</summary>
public sealed partial class LabelStyleOption(string id, string name, int depth) : ObservableObject
{
    /// <summary>The look a label would have in this style, for a preview.</summary>
    [ObservableProperty]
    private ResolvedLabelStyle? _look;

    /// <summary>The text to preview it with.</summary>
    [ObservableProperty]
    private string _sample = Strings.Get("labelProperties.aLabelInThisStyle", "A label in this style");

    /// <summary>A note's style: the sample is Markdown.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(PreviewHeight))]
    private bool _markdown;

    /// <summary>
    ///   The least the preview is: a note's is taller, for its lines; a label's grows to fit its text (LabelStylePreview
    ///   measures it).
    /// </summary>
    public double PreviewHeight => Markdown ? 110 : 48;

    public string Id { get; } = id;

    public int Depth { get; } = depth;

    /// <summary>Changes in place as the style is renamed, so the lists needn't be rebuilt (which took the focus).</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(Shown))]
    private string _name = name;

    public string Shown => new string(' ', Depth * 4) + Name;

    public override string ToString() => Shown;
}
