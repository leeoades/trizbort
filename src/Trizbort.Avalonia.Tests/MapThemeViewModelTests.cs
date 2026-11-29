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

    [Test]
    public void Initialize_SelectsTheThemeTheMapMatches_WithNoRowForTheMap()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);

        var vm = NewViewModel();

        vm.Themes.ShouldAllBe(entry => entry.Group == ThemeGroup.BuiltIn);
        vm.SelectedEntry!.Name.ShouldBe(Classic);
        vm.CanApply.ShouldBeTrue();
        vm.Themes.Count(entry => entry.StartsGroup).ShouldBe(1);
    }

    [Test]
    public void Initialize_ListsTheMapFirst_WhenItsLookHasChanged()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);
        Settings.LineWidth = 7;

        var vm = NewViewModel();

        vm.Themes[0].Group.ShouldBe(ThemeGroup.ThisMap);
        vm.SelectedEntry.ShouldBeSameAs(vm.Themes[0]);
        vm.CanApply.ShouldBeFalse();
        vm.Themes.Count.ShouldBe(MapTheme.BuiltInThemes().Count + 1);
        vm.SelectedNote.ShouldContain("Export Theme");
        vm.SuggestedExportName.ShouldBe("My theme");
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
    public void ExportCurrentLook_WritesAFile_AddsItToMyThemes_AndTheMapNowMatchesIt()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);
        Settings.LineWidth = 7;
        var vm = NewViewModel();
        var path = Path.Combine(Path.GetTempPath(), "trizbort-" + Guid.NewGuid().ToString("N"), "Lighthouse.trizbort-theme");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            var entry = vm.ExportCurrentLook(path);

            MapTheme.Load(path).Name.ShouldBe("Lighthouse");
            MapTheme.SameLook(MapTheme.Load(path), MapTheme.Capture("x")).ShouldBeTrue();
            entry.IsMine.ShouldBeTrue();
            vm.SelectedEntry.ShouldBeSameAs(entry);
            vm.Themes.ShouldNotContain(e => e.Group == ThemeGroup.ThisMap);
            NewViewModel().SelectedEntry!.Name.ShouldBe("Lighthouse");
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }

    [Test]
    public void MyThemes_CanBeRenamedAndDeleted()
    {
        MapTheme.BuiltInThemes()[0].Apply(false);
        Settings.LineWidth = 7;
        var vm = NewViewModel();
        var path = Path.Combine(Path.GetTempPath(), "trizbort-" + Guid.NewGuid().ToString("N") + ".trizbort-theme");
        try
        {
            var entry = vm.ExportCurrentLook(path);

            entry.Name = "Coast";
            NewViewModel().Themes.Single(e => e.IsMine).Name.ShouldBe("Coast");

            vm.DeleteTheme(entry);
            vm.Themes.ShouldNotContain(entry);
            vm.Themes[0].Group.ShouldBe(ThemeGroup.ThisMap);
            vm.SelectedEntry.ShouldNotBeNull();
            NewViewModel().Themes.ShouldNotContain(e => e.IsMine);
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
