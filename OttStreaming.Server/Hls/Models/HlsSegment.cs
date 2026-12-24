namespace OttStreaming.Server.Hls.Models;

public sealed record HlsSegment(
    int Index,
    long SequenceNumber,
    string Uri,
    TimeSpan Duration,
    TimeSpan StartTime)
{
    public TimeSpan EndTime => StartTime + Duration;

    public bool Contains(TimeSpan position) => position >= StartTime && position < EndTime;
}