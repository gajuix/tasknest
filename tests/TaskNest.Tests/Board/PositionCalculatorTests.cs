using FluentAssertions;
using TaskNest.Application.Common;

namespace TaskNest.Tests.Board;

/// <summary>PositionCalculator algoritması — tüm edge case'ler.</summary>
public class PositionCalculatorTests
{
    [Fact]
    public void Calculate_EmptyList_Returns100()
    {
        var pos = PositionCalculator.Calculate(null, null);
        pos.Should().Be(100m);
    }

    [Fact]
    public void Calculate_InsertAtTop_ReturnsHalfOfFirst()
    {
        // Listenin başına ekle: ilk öğe 200 → yeni = 100
        var pos = PositionCalculator.Calculate(null, 200m);
        pos.Should().Be(100m);
    }

    [Fact]
    public void Calculate_InsertAtBottom_ReturnsLastPlusHundred()
    {
        var pos = PositionCalculator.Calculate(300m, null);
        pos.Should().Be(400m);
    }

    [Fact]
    public void Calculate_InsertBetween_ReturnsAverage()
    {
        var pos = PositionCalculator.Calculate(100m, 200m);
        pos.Should().Be(150m);
    }

    [Fact]
    public void Calculate_InsertBetween_UnevenGap()
    {
        var pos = PositionCalculator.Calculate(100m, 101m);
        pos.Should().Be(100.5m);
    }

    [Fact]
    public void Calculate_InsertAtTopOfSingleItem_ReturnsHalf()
    {
        var pos = PositionCalculator.Calculate(null, 100m);
        pos.Should().Be(50m);
    }

    [Fact]
    public void NeedsRebalance_GapLargeEnough_ReturnsFalse()
    {
        PositionCalculator.NeedsRebalance(100m, 100.002m).Should().BeFalse();
    }

    [Fact]
    public void NeedsRebalance_GapTooSmall_ReturnsTrue()
    {
        PositionCalculator.NeedsRebalance(100m, 100.0005m).Should().BeTrue();
    }
}
