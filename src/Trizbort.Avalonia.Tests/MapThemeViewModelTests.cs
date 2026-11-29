using Avalonia.Headless.NUnit;
using NUnit.Framework;
using Shouldly;
using Trizbort.Avalonia.ViewModels;
using Trizbort.Domain.Application;
using Trizbort.Setup;

namespace Trizbort.Avalonia.Tests;

[TestFixture]
[NonParallelizable]
[Category("Unit")]
public class MapThemeViewModelTests
{
    private Project? _previousProject;

    [SetUp]
    public void SetUp()
    {
        _previousProject = Project.Current;
        Project.Current = new Project();
        Settings.Reset();
        _folder = Path.Combine(Path.GetTempPath(), "trizbort-themes-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        var created = Project.Current;
        Project.Current = _previousProject!;
        created.Dispose();
        Settings.Reset();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private string _folder = string.Empty;

    private MapThemeViewModel NewViewModel()
    {
        var vm = new MapThemeViewModel { Library = new ThemeLibrary(_folder) };
        vm.Initialize();
        return vm;
    }

    private static string Classic => MapTheme.BuiltInThemes()[0].Name;

    [AvaloniaTest]
    public void Initialize_SelectsTheThemeTheMapMatches_WithNoCustomRow()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);

        var vm = NewViewModel();

        vm.Themes.ShouldAllBe(entry => entry.Group == ThemeGroup.BuiltIn);
        vm.SelectedEntry!.Name.ShouldBe(Classic);
        vm.IsReadOnly.ShouldBeTrue();
        vm.Designer!.IsEditable.ShouldBeFalse();
        vm.Themes.Count(entry => entry.ShowsHeading).ShouldBe(1);
    }

    [AvaloniaTest]
    public void AChangedMap_IsListedFirstAsCustom_AndStaysListed()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);
        Settings.LineWidth = 7;

        var vm = NewViewModel();

        var custom = vm.Themes[0];
        custom.Group.ShouldBe(ThemeGroup.Custom);
        custom.Name.ShouldBe(MapThemeViewModel.CustomName);
        custom.ShowsHeading.ShouldBeFalse();
        vm.SelectedEntry.ShouldBeSameAs(custom);
        vm.Designer!.IsEditable.ShouldBeTrue();

        vm.SelectedEntry = vm.Themes.First(e => e.Name == "Parchment");
        vm.SelectedEntry = custom;
        vm.Themes.ShouldContain(custom);
        vm.SelectedTheme!.LineWidth.ShouldBe(7);
    }

    [AvaloniaTest]
    public void BuiltInThemes_CantBeChanged_ButADuplicateCan()
    {
        var vm = NewViewModel();
        var parchment = vm.Themes.First(e => e.Name == "Parchment");
        vm.SelectedEntry = parchment;
        var width = parchment.Theme.LineWidth;

        vm.Designer!.Thicker();
        parchment.Theme.LineWidth.ShouldBe(width);
        parchment.IsChanged.ShouldBeFalse();

        var copy = vm.Duplicate(parchment);
        copy.Name.ShouldBe("Parchment copy");
        copy.IsMine.ShouldBeTrue();
        vm.SelectedEntry.ShouldBeSameAs(copy);
        vm.Designer!.IsEditable.ShouldBeTrue();
        vm.Designer.Thicker();
        copy.Theme.LineWidth.ShouldBe(width + 0.5f);
        copy.IsChanged.ShouldBeTrue();
        vm.HasChanges.ShouldBeTrue();
    }

    [AvaloniaTest]
    public void ChangesToMyThemes_AreSavedOnlyWhenKept()
    {
        var vm = NewViewModel();
        var copy = vm.Duplicate(vm.Themes.First(e => e.Name == "Parchment"));
        copy.Name = "Coast";
        vm.Designer!.Thicker();

        NewViewModel().Themes.Single(e => e.IsMine).Name.ShouldBe("Parchment copy");

        vm.SaveChangedThemes();
        var reopened = NewViewModel().Themes.Single(e => e.IsMine);
        reopened.Name.ShouldBe("Coast");
        reopened.Theme.LineWidth.ShouldBe(copy.Theme.LineWidth);
        reopened.Theme.RoomProperties.ShouldAllBe(p => p.Key == null);
    }

    [AvaloniaTest]
    public void SameLook_IgnoresNameAndRestoresIt()
    {
        var a = MapTheme.Capture("one");
        var b = MapTheme.Capture("two");

        MapTheme.SameLook(a, b).ShouldBeTrue();
        a.Name.ShouldBe("one");
        b.Name.ShouldBe("two");
    }

    [AvaloniaTest]
    public void ImportTheme_StaysInMyThemes_OnTheNextOpening()
    {
        var file = Path.Combine(Path.GetTempPath(), "trizbort-" + Guid.NewGuid().ToString("N") + ".trizbort-theme");
        try
        {
            MapTheme.BuiltInThemes()[1].Save(file);
            var vm = NewViewModel();

            var entry = vm.ImportTheme(file);

            entry.IsMine.ShouldBeTrue();
            vm.SelectedEntry.ShouldBeSameAs(entry);
            entry.ShowsHeading.ShouldBeTrue();
            File.Delete(file);
            NewViewModel().Themes.Single(e => e.IsMine).Name.ShouldBe(MapTheme.BuiltInThemes()[1].Name);
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
        }
    }

    [AvaloniaTest]
    public void ExportAndDelete()
    {
        var vm = NewViewModel();
        var copy = vm.Duplicate(vm.Themes.First(e => e.Name == "Dark"));
        vm.Designer!.Thicker();
        var path = Path.Combine(Path.GetTempPath(), "trizbort-" + Guid.NewGuid().ToString("N") + ".trizbort-theme");
        try
        {
            MapThemeViewModel.ExportTheme(copy, path);
            MapTheme.Load(path).LineWidth.ShouldBe(copy.Theme.LineWidth);

            vm.DeleteTheme(copy);
            vm.Themes.ShouldNotContain(copy);
            NewViewModel().Themes.ShouldNotContain(e => e.IsMine);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
