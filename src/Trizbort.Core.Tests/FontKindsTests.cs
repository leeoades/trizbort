using System;
using NUnit.Framework;
using Shouldly;
using Trizbort.Setup;

namespace Trizbort.Core.Tests;

/// <summary>The font chooser's groups: what kind each font is (Lee, 8 Dec 2026).</summary>
[TestFixture]
[Category("Unit")]
public class FontKindsTests
{
  /// <summary>An OS/2 table with just the family class and PANOSE filled in.</summary>
  private static byte[] Os2(byte familyClass, params byte[] panose)
  {
    var table = new byte[96];
    table[30] = familyClass;
    panose.CopyTo(table, 32);
    return table;
  }

  [TestCase("Georgia", FontKind.Serif)]
  [TestCase("Times New Roman", FontKind.Serif)]
  [TestCase("Arial", FontKind.SansSerif)]
  [TestCase("Arial Black", FontKind.SansSerif)]
  [TestCase("segoe ui", FontKind.SansSerif)]
  [TestCase("Segoe UI Semibold", FontKind.SansSerif)]
  [TestCase("Segoe UI Symbol", FontKind.Symbol)]
  [TestCase("Segoe Print", FontKind.Script)]
  [TestCase("Consolas", FontKind.FixedWidth)]
  [TestCase("Courier New", FontKind.FixedWidth)]
  [TestCase("Lucida Sans Typewriter", FontKind.FixedWidth)]
  [TestCase("Lucida Sans Unicode", FontKind.SansSerif)]
  [TestCase("Wingdings 2", FontKind.Symbol)]
  [TestCase("Webdings", FontKind.Symbol)]
  [TestCase("Impact", FontKind.Decorative)]
  [TestCase("Gill Sans Ultra Bold", FontKind.Decorative)]
  [TestCase("Gill Sans MT", FontKind.SansSerif)]
  public void WellKnownFonts_AreListed(string family, FontKind kind)
  {
    FontKinds.Classify(family, false, ReadOnlySpan<byte>.Empty).ShouldBe(kind);
  }

  [Test]
  public void TheListWins_OverWhatTheFontSays()
  {
    // Georgia is a serif, even if its table were to say it's a script
    FontKinds.Classify("Georgia", true, Os2(10, 3)).ShouldBe(FontKind.Serif);
  }

  [TestCase("Noto Sans Mono", FontKind.FixedWidth)]
  [TestCase("JetBrains Mono", FontKind.FixedWidth)]
  [TestCase("Fira Code", FontKind.FixedWidth)]
  [TestCase("SFMono", FontKind.FixedWidth)]
  [TestCase("Noto Sans Symbols", FontKind.Symbol)]
  [TestCase("Material Icons", FontKind.Symbol)]
  [TestCase("Edwardian Script ITC", FontKind.Script)]
  [TestCase("Lucida Handwriting", FontKind.Script)]
  [TestCase("Noto Serif", FontKind.Serif)]
  [TestCase("Roboto Slab", FontKind.Serif)]
  [TestCase("DejaVu Sans", FontKind.SansSerif)]
  [TestCase("Liberation Sans Narrow", FontKind.SansSerif)]
  public void TheName_SaysTheKind(string family, FontKind kind)
  {
    FontKinds.Classify(family, false, ReadOnlySpan<byte>.Empty).ShouldBe(kind);
  }

  [Test]
  public void AFixedWidthFont_IsFixedWidth()
  {
    FontKinds.Classify("Quirky", true, ReadOnlySpan<byte>.Empty).ShouldBe(FontKind.FixedWidth);
  }

  [TestCase((byte)0, new byte[] { 3 }, FontKind.Script)]
  [TestCase((byte)0, new byte[] { 4 }, FontKind.Decorative)]
  [TestCase((byte)0, new byte[] { 5 }, FontKind.Symbol)]
  [TestCase((byte)0, new byte[] { 2, 2, 0, 9 }, FontKind.FixedWidth)]
  [TestCase((byte)1, new byte[] { 0 }, FontKind.Serif)]
  [TestCase((byte)8, new byte[] { 0 }, FontKind.SansSerif)]
  [TestCase((byte)9, new byte[] { 0 }, FontKind.Decorative)]
  [TestCase((byte)10, new byte[] { 0 }, FontKind.Script)]
  [TestCase((byte)12, new byte[] { 0 }, FontKind.Symbol)]
  [TestCase((byte)0, new byte[] { 2, 11 }, FontKind.SansSerif)]
  [TestCase((byte)0, new byte[] { 2, 5 }, FontKind.Serif)]
  public void TheFontsTable_SaysTheKind(byte familyClass, byte[] panose, FontKind kind)
  {
    FontKinds.Classify("Quirky", false, Os2(familyClass, panose)).ShouldBe(kind);
  }

  [Test]
  public void AFontThatSaysNothing_IsOther()
  {
    FontKinds.Classify("Quirky", false, ReadOnlySpan<byte>.Empty).ShouldBe(FontKind.Other);
    FontKinds.Classify("Quirky", false, Os2(0, 0)).ShouldBe(FontKind.Other);
    FontKinds.Classify("Quirky", false, new byte[10]).ShouldBe(FontKind.Other);
    FontKinds.Classify("", false, ReadOnlySpan<byte>.Empty).ShouldBe(FontKind.Other);
  }

  [Test]
  public void EveryKind_IsInTheOrder()
  {
    foreach (var kind in Enum.GetValues<FontKind>()) FontKinds.Order.ShouldContain(kind);
  }
}
