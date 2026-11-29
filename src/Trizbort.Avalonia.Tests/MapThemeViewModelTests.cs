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
        _folder = Path.Combine(Path.GetTempPath(), "trizbort-themes-" + Guid.NewGuid().ToString("N"));
    }

    [TearDown]
    public void TearDown()
    {
        var created = Project.Current;
        Project.Current = _previousProject!;
        created.Dispose();
        if (Directory.Exists(_folder)) Directory.Delete(_folder, true);
    }

    private string _folder = string.Empty;

    private MapThemeViewModel NewViewModel()
    {
        var vm = new MapThemeViewModel { Library = new ThemeLibrary(_folder) };
        vm.Initialize();
        return vm;
    }

    [Test]
    public void Initialize_ListsTheMapFirst_ThenBuiltIn_AndSelectsTheMap()
    {
        var vm = NewViewModel();

        vm.Themes[0].Name.ShouldBe(MapThemeViewModel.CurrentThemeName);
        vm.Themes[0].Group.ShouldBe(ThemeGroup.ThisMap);
        vm.SelectedTheme.ShouldBeSameAs(vm.CurrentTheme);
        vm.Themes.Count.ShouldBe(MapTheme.BuiltInThemes().Count + 1);
        vm.Themes.Count(entry => entry.StartsGroup).ShouldBe(2);
        vm.Themes.Skip(1).ShouldAllBe(entry => entry.Group == ThemeGroup.BuiltIn && !entry.IsMine);
        vm.SelectedNote.ShouldContain("changes nothing");
    }

    [Test]
    public void SameLook_IgnoresNameAndRestoresIt()
    {
        var a = MapTheme.Capture("one");
        var b = MapTheme.Capture("two");

        MapTheme.SameLook(a, b).ShouldBeTrue();
        a.Name.ShouldBe("one");
        b.Name.ShouldBe("two");
    }

    [Test]
    public void ImportTheme_StaysInMyThemes_OnTheNextOpening()
    {
        var file = Path.Combine(_folder, "..", Path.GetFileName(_folder) + "-shared.trizbort-theme");
        try
        {
            MapTheme.BuiltInThemes()[1].Save(file);
            var vm = NewViewModel();

            var entry = vm.ImportTheme(file);

            entry.IsMine.ShouldBeTrue();
            vm.SelectedEntry.ShouldBeSameAs(entry);
            entry.StartsGroup.ShouldBeTrue();
            File.Delete(file);
            NewViewModel().Themes.Single(e => e.IsMine).Name.ShouldBe(MapTheme.BuiltInThemes()[1].Name);
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
        }
    }

    [Test]
    public void SaveCurrentLook_AddsMyTheme_RenamesAndDeletes()
    {
        var vm = NewViewModel();

        var first = vm.SaveCurrentLook();
        var second = vm.SaveCurrentLook();
        first.Name.ShouldBe(MapThemeViewModel.NewThemeName);
        second.Name.ShouldBe(MapThemeViewModel.NewThemeName + " 2");
        MapTheme.SameLook(second.Theme, MapTheme.Capture("x")).ShouldBeTrue();

        second.Name = "Lighthouse";
        NewViewModel().Themes.Where(e => e.IsMine).Select(e => e.Name).ShouldBe(new[] { "Lighthouse", "My theme" });

        vm.DeleteTheme(second);
        vm.Themes.ShouldNotContain(second);
        vm.SelectedEntry.ShouldNotBeNull();
        NewViewModel().Themes.Where(e => e.IsMine).Select(e => e.Name).ShouldBe(new[] { "My theme" });
    }

    [Test]
    public void ExportTheme_WritesTheThemeToShare()
    {
        var vm = NewViewModel();
        var entry = vm.SaveCurrentLook();
        var path = Path.Combine(Path.GetTempPath(), "trizbort-theme-" + Guid.NewGuid().ToString("N") + ".trizbort-theme");
        try
        {
            MapThemeViewModel.ExportTheme(entry, path);
            MapTheme.SameLook(MapTheme.Load(path), entry.Theme).ShouldBeTrue();
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Test]
    public void ApplyWarning_MentionsUndoAndStyles()
    {
        MapThemeViewModel.ApplyWarning(true).ShouldContain("Edit > Undo");
        MapThemeViewModel.ApplyWarning(true).ShouldContain("custom styling");
        MapThemeViewModel.ApplyWarning(false).ShouldNotContain("custom styling");
    }
}
