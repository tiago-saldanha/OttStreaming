namespace OttStreaming.Server.Hls.Models;

public sealed class HlsMediaPlaylist(
    int version,
    TimeSpan targetDuration,
    long mediaSequence,
    HlsPlaylistType? playlistType,
    bool hasEndList,
    IReadOnlyList<HlsSegment> segments)
{
    public int Version { get; } = version;
    public TimeSpan TargetDuration { get; } = targetDuration;
    public long MediaSequence { get; } = mediaSequence;
    public HlsPlaylistType? PlaylistType { get; } = playlistType;
    public bool HasEndList { get; } = hasEndList;
    public IReadOnlyList<HlsSegment> Segments { get; } = Array.AsReadOnly(segments.ToArray());
    public TimeSpan Duration => Segments.Count == 0 ? TimeSpan.Zero : Segments[^1].EndTime;
    public bool IsVod => PlaylistType == HlsPlaylistType.Vod;
    public bool IsEvent => PlaylistType == HlsPlaylistType.Event;
    public bool IsLive => !HasEndList;
    public HlsSegment? FindSegmentLinear(TimeSpan position) => Segments.FirstOrDefault(segment => segment.Contains(position));
    public HlsSegment? FindSegmentBinary(TimeSpan position)
    {
        if (position < TimeSpan.Zero || position >= Duration)
            return null;

        int low = 0;
        int high = Segments.Count - 1;

        while (low <= high)
        {
            int mid = low + (high - low) / 2;

            var segment = Segments[mid];

            if (position < segment.StartTime)
            {
                high = mid - 1;
            }
            else if (position >= segment.EndTime)
            {
                low = mid + 1;
            }
            else
            {
                return segment;
            }
        }

        return null;
    }
}