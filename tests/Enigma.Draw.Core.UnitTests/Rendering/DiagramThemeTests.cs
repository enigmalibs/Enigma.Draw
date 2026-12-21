using System;
using System.Linq;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Core.Rendering;
using Xunit;

namespace Enigma.Draw.Core.UnitTests.Rendering;

public sealed class DiagramThemeTests
{
    public static TheoryData<DiagramThemeKind> Kinds => [DiagramThemeKind.Light, DiagramThemeKind.Dark];

    [Theory]
    [MemberData(nameof(Kinds))]
    public void EveryPaletteEntry_HasADistinctFill(DiagramThemeKind kind)
    {
        DiagramTheme theme = DiagramTheme.For(kind);
        ShapeColor[] colors = Enum.GetValues<ShapeColor>();

        Assert.Equal(10, colors.Length);
        Assert.Equal(colors.Length, colors.Select(color => theme.Resolve(color).Fill).Distinct().Count());
        Assert.All(colors, color => Assert.Equal(theme.Text, theme.Resolve(color).Text));
        Assert.Equal(kind, theme.Kind);
    }

    [Fact]
    public void TheValues_AreThePlannedOnes()
    {
        Assert.Equal("#F7F8FA", DiagramTheme.Light.CanvasBackground.ToHex());
        Assert.Equal("#1E1F22", DiagramTheme.Dark.CanvasBackground.ToHex());
        Assert.Equal("#FAD4D4", DiagramTheme.Light.Resolve(ShapeColor.Red).Fill.ToHex());
        Assert.Equal("#E08A87", DiagramTheme.Dark.Resolve(ShapeColor.Red).Stroke.ToHex());
        Assert.Equal(DiagramTheme.Light.Accent, DiagramTheme.Dark.Accent);
    }

    [Fact]
    public void AnUnknownColour_IsTheDefault()
        => Assert.Equal(DiagramTheme.Light.Resolve(ShapeColor.Default), DiagramTheme.Light.Resolve((ShapeColor)99));

    [Theory]
    [MemberData(nameof(Kinds))]
    public void ThePreviewVariant_DrawsDefaultsInTheTextColour_AndKeepsTheRest(DiagramThemeKind kind)
    {
        DiagramTheme theme = DiagramTheme.For(kind);
        DiagramTheme icons = theme.ForIcons();

        Assert.Equal(theme.Text, icons.Resolve(ShapeColor.Default).Stroke);
        Assert.Equal(theme.Resolve(ShapeColor.Default).Fill, icons.Resolve(ShapeColor.Default).Fill);
        Assert.Equal(theme.Text, icons.ConnectorStroke);
        Assert.Equal(theme.Text, icons.ConnectorColor(ShapeColor.Default));
        Assert.Equal(theme.Resolve(ShapeColor.Blue), icons.Resolve(ShapeColor.Blue));
        Assert.Equal((theme.Kind, theme.CanvasBackground, theme.Text, theme.Accent), (icons.Kind, icons.CanvasBackground, icons.Text, icons.Accent));
        Assert.Same(icons, theme.ForIcons());
        Assert.NotEqual(theme.Text, theme.Resolve(ShapeColor.Default).Stroke);
    }
}
