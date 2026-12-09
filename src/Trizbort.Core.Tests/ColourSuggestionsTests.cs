using System.Drawing;
using System.Linq;
using NUnit.Framework;
using Shouldly;
using Trizbort.Domain.Elements;
using Trizbort.Domain.Misc;
using Trizbort.Setup;
using CoreColors = Trizbort.Domain.Misc.Colors;

namespace Trizbort.Core.Tests;

/// <summary>The colour picker's suggestions and the map's own colours (Lee, 9 Dec 2026).</summary>
[NonParallelizable]
public class ColourSuggestionsTests : CanvasGestureTestBase
{
  [Test]
  public void EverySet_HasEightDifferentColours()
  {
    ColourSuggestions.Sets.Count.ShouldBeGreaterThanOrEqualTo(10);
    foreach (var set in ColourSuggestions.Sets)
    {
      set.Count.ShouldBe(8);
      set.Select(c => c.ToArgb()).Distinct().Count().ShouldBe(8);
    }
  }

  [Test]
  public void TheSets_WrapRoundBothWays()
  {
    var count = ColourSuggestions.Sets.Count;
    ColourSuggestions.Wrap(count).ShouldBe(0);
    ColourSuggestions.Wrap(-1).ShouldBe(count - 1);
    ColourSuggestions.Set(count + 2).ShouldBe(ColourSuggestions.Set(2));
  }

  [Test]
  public void APaleColour_IsLighter_AndTheSameHue()
  {
    var pale = ColourSuggestions.Pale(Color.FromArgb(0x1F, 0x4E, 0x79));
    pale.GetBrightness().ShouldBeGreaterThan(Color.FromArgb(0x1F, 0x4E, 0x79).GetBrightness());
    pale.B.ShouldBeGreaterThan(pale.R);
    ColourSuggestions.Pale(Color.Black, 0.5f).ShouldBe(Color.FromArgb(255, 128, 128, 128));
  }

  [Test]
  public void InThisMap_AreTheColoursUsed_MostUsedFirst()
  {
    var teal = Color.FromArgb(0x2E, 0xC4, 0xB6);
    var plum = Color.FromArgb(0x8E, 0x3B, 0x5F);
    var a = AddRoom(0, 0);
    var b = AddRoom(100, 0);
    var c = AddRoom(200, 0);
    a.RoomFillColor = b.RoomFillColor = c.RoomFillColor = teal;
    a.RoomBorderColor = plum;

    var used = ColourSuggestions.UsedIn(CurrentProject).Select(colour => colour.ToArgb()).ToList();

    used.ShouldContain(teal.ToArgb());
    used.ShouldContain(plum.ToArgb());
    used.IndexOf(teal.ToArgb()).ShouldBeLessThan(used.IndexOf(plum.ToArgb()));
    used.ShouldContain(Color.FromArgb(255, Settings.Color[CoreColors.Canvas]).ToArgb());
  }

  [Test]
  public void InThisMap_LeavesOut_NoColour_AndTheSelectionColours()
  {
    var original = Settings.Color[CoreColors.SelectedLine];
    var odd = Color.FromArgb(0x12, 0x34, 0x56);
    Settings.Color[CoreColors.SelectedLine] = odd;
    try
    {
      AddRoom(0, 0).RoomFillColor = Color.Transparent;
      var used = ColourSuggestions.UsedIn(CurrentProject);
      used.ShouldNotContain(c => c.A == 0);
      used.Select(c => c.ToArgb()).ShouldNotContain(odd.ToArgb());
      used.Count.ShouldBeLessThanOrEqualTo(ColourSuggestions.MostUsed);
    }
    finally
    {
      Settings.Color[CoreColors.SelectedLine] = original;
    }
  }
}
