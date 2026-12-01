using GameForge.Core.Assets;
using GameForge.Core.Common;
using GameForge.Core.Styles;

namespace GameForge.Core.Tests;

public sealed class ValueObjectTests
{
    [Theory]
    [InlineData("watercolor-1996")]
    [InlineData("character.concept")]
    [InlineData("a1")]
    public void Slug_WithLowercaseSegments_KeepsValue(string value)
    {
        var slug = new Slug(value);

        Assert.Equal(value, slug.Value);
    }

    [Theory]
    [InlineData("Watercolor")]
    [InlineData("two words")]
    [InlineData("trailing-")]
    [InlineData("double--dash")]
    [InlineData("")]
    public void Slug_WithInvalidText_Throws(string value)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Slug(value));
    }

    [Fact]
    public void Slug_LongerThanLimit_Throws()
    {
        var value = new string('a', 65);

        Assert.Throws<ArgumentException>(() => new Slug(value));
    }

    [Fact]
    public void Sha256HashOfText_KnownInput_MatchesDigest()
    {
        var hash = Sha256Hash.OfText("abc");

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", hash.Value);
    }

    [Theory]
    [InlineData("BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD")]
    [InlineData("ba7816bf")]
    [InlineData("zz7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad")]
    public void Sha256Hash_NotLowercaseHexDigest_Throws(string value)
    {
        Assert.Throws<ArgumentException>(() => new Sha256Hash(value));
    }

    [Fact]
    public void PaletteColor_WithoutHex_KeepsHexUnset()
    {
        var color = new PaletteColor("Ochre", hex: null);

        Assert.Null(color.Hex);
    }

    [Theory]
    [InlineData("#C08040")]
    [InlineData("c08040")]
    [InlineData("#c0804")]
    public void PaletteColor_WithMalformedHex_Throws(string hex)
    {
        Assert.Throws<ArgumentException>(() => new PaletteColor("Ochre", hex));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    public void PaletteColor_BlankName_Throws(string name)
    {
        Assert.Throws<ArgumentException>(() => new PaletteColor(name, hex: null));
    }

    [Theory]
    [InlineData("", "Thin ink outlines.")]
    [InlineData(" ", "Thin ink outlines.")]
    [InlineData("Linework", "")]
    [InlineData("Linework", " ")]
    public void StyleSection_BlankHeadingOrText_Throws(string heading, string text)
    {
        Assert.Throws<ArgumentException>(() => new StyleSection(heading, text));
    }

    [Fact]
    public void StyleSection_ListText_StartsOnNewLine()
    {
        var section = new StyleSection("Avoid", "- photorealism\n- 3D rendering");

        var text = section.ToPromptText();

        Assert.Equal("Avoid:\n- photorealism\n- 3D rendering", text);
    }

    [Fact]
    public void StyleSection_ProseText_FollowsHeadingOnSameLine()
    {
        var section = new StyleSection("Linework", "Thin ink outlines.");

        var text = section.ToPromptText();

        Assert.Equal("Linework: Thin ink outlines.", text);
    }

    public static TheoryData<string[]> InvalidDominantColors =>
        new()
        {
            { ["Ochre"] },
            { ["Ochre", "Rust", "Slate blue", "Moss"] },
            { ["Ochre", "ochre"] },
            { ["Ochre", " "] },
        };

    [Theory]
    [MemberData(nameof(InvalidDominantColors))]
    public void AssetSubject_DominantColorsOutsideTwoToThreeDistinct_Throws(string[] colors)
    {
        Assert.Throws<ArgumentException>(() => DomainFixtures.Subject(colors));
    }

    [Fact]
    public void AssetSubjectToPromptText_OptionalFieldsBlank_OmitsTheirLines()
    {
        var subject = new AssetSubject(" A wandering swordsman ", ["Ochre", "Rust"], personality: " ", distinctiveFeatures: null);

        var text = subject.ToPromptText();

        Assert.Equal("Subject: A wandering swordsman\nDominant colors: Ochre, Rust", text);
    }
}
