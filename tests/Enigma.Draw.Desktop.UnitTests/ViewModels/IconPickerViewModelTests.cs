using System.Linq;
using Enigma.Draw.Core.Model;
using Enigma.Draw.Desktop.Services;
using Enigma.Draw.Desktop.ViewModels;
using Enigma.Icons.Phosphor;
using Xunit;

namespace Enigma.Draw.Desktop.UnitTests.ViewModels;

public sealed class IconPickerViewModelTests
{
    private readonly IconPickerViewModel _picker = new();

    [Fact]
    public void AnEmptySearch_Shows300Of1512()
    {
        Assert.Equal(1512, IconPickerViewModel.TotalCount);
        Assert.Equal(300, _picker.Results.Count);
        Assert.Equal("Showing 300 of 1,512 — refine the search", _picker.ResultSummary);
    }

    [Fact]
    public void ASearch_KeepsOnlyNamesContainingIt_CaseIgnored()
    {
        _picker.Search = "ARROW";

        Assert.NotEmpty(_picker.Results);
        Assert.All(_picker.Results, entry => Assert.Contains("arrow", entry.Name));
        Assert.Equal($"{_picker.Results.Count} icons", _picker.ResultSummary);
    }

    [Fact]
    public void ASpace_MatchesAHyphen()
    {
        _picker.Search = "arrow right";

        Assert.Contains(_picker.Results, entry => entry.Name == "arrow-right");
        Assert.All(_picker.Results, entry => Assert.Contains("arrow-right", entry.Name));
    }

    [Fact]
    public void NoMatch_IsEmpty()
    {
        _picker.Search = "zzzz-no-such-icon";

        Assert.Empty(_picker.Results);
        Assert.Equal("No icon matches the search", _picker.ResultSummary);
    }

    [Fact]
    public void TheChoice_IsTheSelectedIconInTheWeight()
    {
        Assert.Null(_picker.Choice);

        _picker.Search = "lightbulb";
        _picker.Selected = _picker.Results.First(entry => entry.Name == "lightbulb");
        _picker.Weight = PhosphorWeight.Bold;

        Assert.Equal(new IconChoice("lightbulb", IconWeight.Bold), _picker.Choice);
    }

    [Fact]
    public void ASearchThatHidesTheSelection_ClearsIt()
    {
        _picker.Search = "lightbulb";
        _picker.Selected = _picker.Results[0];

        _picker.Search = "heart";

        Assert.Null(_picker.Selected);
    }

    [Fact]
    public void Preselect_TakesTheWeight_AndSelectsAShownIcon()
    {
        _picker.Preselect(new IconChoice("acorn", IconWeight.Fill));

        Assert.Equal(PhosphorWeight.Fill, _picker.Weight);
        Assert.Equal("acorn", _picker.Selected?.Name);
    }

    [Fact]
    public void TheWeights_MapBothWays()
        => Assert.All(
            System.Enum.GetValues<IconWeight>(),
            weight => Assert.Equal(weight, IconPickerViewModel.ToIconWeight(IconPickerViewModel.ToPhosphorWeight(weight))));
}
