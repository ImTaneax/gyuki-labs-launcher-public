using System;
using System.Globalization;
using GyukiLabs.Launcher;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Graphics;

public sealed class RenderScaleTests
{
    [Theory]
    [InlineData(0.0, "0%")]
    [InlineData(0.5, "50%")]
    [InlineData(0.67, "67%")]
    [InlineData(1.0, "100%")]
    public void PercentageFromFraction_RoundTripFriendly(double fraction, string expected)
    {
        var result = GraphicsViewModel.PercentageFromFraction(fraction);
        Assert.Equal(expected, result);
    }

    [Theory]
    [InlineData("0%", 0.0)]
    [InlineData("50%", 0.5)]
    [InlineData("67%", 0.67)]
    [InlineData("100%", 1.0)]
    [InlineData("150%", 1.5)]
    public void FractionFromPercentage_ParsesInvariant(string input, double expected)
    {
        var result = GraphicsViewModel.FractionFromPercentage(input);
        Assert.Equal(expected, result, 3);
    }

    [Fact]
    public void RenderScale_RoundTrip_IsStable()
    {
        var values = new[] { 0.10, 0.25, 0.50, 0.67, 0.75, 1.0, 1.25, 1.5, 2.0 };
        foreach (var v in values)
        {
            var pct = GraphicsViewModel.PercentageFromFraction(v);
            var back = GraphicsViewModel.FractionFromPercentage(pct);
            Assert.Equal(Math.Round(v * 100) / 100.0, Math.Round(back * 100) / 100.0, 2);
        }
    }

    [Fact]
    public void FractionFromPercentage_IsCultureInvariant()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var result = GraphicsViewModel.FractionFromPercentage("67%");
            Assert.Equal(0.67, result, 2);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
