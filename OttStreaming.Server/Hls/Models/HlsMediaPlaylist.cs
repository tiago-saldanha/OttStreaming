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
}