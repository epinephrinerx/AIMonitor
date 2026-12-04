using AIMonitor.Presentation.Wpf.Controls;

namespace AIMonitor.Presentation.Wpf.Tests;

/// <summary>
/// R-028 phase 1 (spec S8 / D11): MeterBar.FillWidth is pure maths, so it is tested directly.
/// Every expected number is hand-calculated from the D11 definition:
/// else min(trackWidth, max(trackWidth × value / 100, thickness)).
/// </summary>
public sealed class MeterBarTests
{
    private const double PosInf = double.PositiveInfinity;
    private const double NegInf = double.NegativeInfinity;
    private const double NaN = double.NaN;

    [Theory]
    [InlineData(50.0, true, 100.0)] // D11 example: 200 × 50 / 100 = 100 ≥ thickness 6 → 100
    [InlineData(1.0, true, 6.0)] // D11 example: 200 × 1 / 100 = 2 < thickness 6 → floor 6 (a dot shows)
    [InlineData(150.0, true, 200.0)] // D11 example: value ≥ 100 → full track 200
    [InlineData(100.0, true, 200.0)] // D11: value ≥ 100 (not just +∞) → trackWidth
    [InlineData(0.0, true, 0.0)] // D11 example: value ≤ 0 → 0
    [InlineData(-5.0, true, 0.0)] // D11 example: value ≤ 0 → 0
    [InlineData(NaN, true, 0.0)] // D11 example: NaN → 0
    [InlineData(PosInf, true, 200.0)] // D11: +∞ → trackWidth
    [InlineData(NegInf, true, 0.0)] // D11: −∞ ≤ 0 → 0
    [InlineData(50.0, false, 0.0)] // D11 example: !hasValue → 0 whatever the value
    public void FillWidth_Track200Thickness6_MatchesTheHandCalculations(double value, bool hasValue, double expected)
    {
        Assert.Equal(expected, MeterBar.FillWidth(trackWidth: 200.0, value, hasValue, thickness: 6.0));
    }

    [Fact]
    public void FillWidth_NearlyFullValue_TakesTheExactShareNotTheCap()
    {
        // Hand: 200 × 99.9 / 100 = 199.8 — between the thickness floor and the track, no clamping.
        // Compared with tolerance: the product and the literal round differently in binary.
        Assert.Equal(199.8, MeterBar.FillWidth(200.0, 99.9, hasValue: true, thickness: 6.0), 6);
    }

    [Theory]
    [InlineData(0.0)] // D11: trackWidth ≤ 0 → 0 ("trackWidth 0 → 0" example included)
    [InlineData(-10.0)] // D11: trackWidth ≤ 0 → 0
    [InlineData(NaN)] // D11: trackWidth not finite → 0
    [InlineData(PosInf)] // D11: trackWidth not finite → 0
    public void FillWidth_NonPositiveOrNonFiniteTrack_IsZero(double trackWidth)
    {
        Assert.Equal(0.0, MeterBar.FillWidth(trackWidth, 50.0, hasValue: true, thickness: 6.0));
    }

    [Theory]
    [InlineData(NaN)] // D11: thickness not finite → treated as 0
    [InlineData(-4.0)] // D11: thickness < 0 → treated as 0
    public void FillWidth_BadThickness_TreatedAsZero(double thickness)
    {
        // With thickness 0 the floor disappears: 200 × 1 / 100 = 2 (instead of the thickness dot).
        Assert.Equal(2.0, MeterBar.FillWidth(200.0, 1.0, hasValue: true, thickness));
    }

    [Fact]
    public void FillWidth_ThicknessLargerThanTrack_NeverExceedsTrackWidth()
    {
        // D11 example: thickness 300, value 1, track 200 → min(200, max(2, 300)) = 200.
        Assert.Equal(200.0, MeterBar.FillWidth(200.0, 1.0, hasValue: true, thickness: 300.0));
    }

    [Theory]
    [InlineData(6.0, 6.0)] // hand: 30 × 10 / 100 = 3 < thickness 6 → the floor wins: 6
    [InlineData(1.0, 3.0)] // hand: 3 ≥ thickness 1 → plain share 30 × 10 / 100 = 3
    [InlineData(0.0, 3.0)] // hand: thickness 0 → plain share 3
    public void FillWidth_SmallTrack_ThicknessFloorApplies(double thickness, double expected)
    {
        Assert.Equal(expected, MeterBar.FillWidth(30.0, 10.0, hasValue: true, thickness));
    }

    [Theory]
    [InlineData(100.0, 100.0)] // D11: exactly 100 → trackWidth
    [InlineData(100.0001, 100.0)] // D11: value ≥ 100 → trackWidth
    [InlineData(0.0001, 6.0)] // hand: 100 × 0.0001 / 100 = 0.01 < thickness 6 → floor 6
    public void FillWidth_BoundaryCases_FollowTheDefinitions(double value, double expected)
    {
        Assert.Equal(expected, MeterBar.FillWidth(100.0, value, hasValue: true, thickness: 6.0));
    }
}
