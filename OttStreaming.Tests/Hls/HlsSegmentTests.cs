using OttStreaming.Server.Hls.Models;
using Xunit;

namespace OttStreaming.Tests.Hls;

public sealed class HlsSegmentTests
{
    private static HlsSegment CreateSegment()
    {
        return new HlsSegment(
            Index: 1,
            SequenceNumber: 1,
            Uri: "segment_001.ts",
            Duration: TimeSpan.FromSeconds(6),
            StartTime: TimeSpan.FromSeconds(6));
    }

    [Fact]
    public void EndTime_ShouldReturnStartTimePlusDuration()
    {
        // Arrange
        var segment = CreateSegment();

        // Act
        var result = segment.EndTime;

        // Assert
        Assert.Equal(TimeSpan.FromSeconds(12), result);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(5.9999999, false)]
    [InlineData(6, true)]
    [InlineData(6.0000001, true)]
    [InlineData(9, true)]
    [InlineData(11.9999999, true)]
    [InlineData(12, false)]
    [InlineData(12.0000001, false)]
    [InlineData(18, false)]
    public void Contains_ShouldRespectTemporalBoundaries(
        double seconds,
        bool expected)
    {
        // Arrange
        var segment = CreateSegment();
        var position = TimeSpan.FromSeconds(seconds);

        // Act
        var result = segment.Contains(position);

        // Assert
        Assert.Equal(expected, result);
    }
}