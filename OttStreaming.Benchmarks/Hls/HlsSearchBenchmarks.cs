using BenchmarkDotNet.Attributes;
using OttStreaming.Server.Hls.Models;

namespace OttStreaming.Benchmarks.Hls;

[MemoryDiagnoser]
public class HlsSearchBenchmarks
{
    private HlsMediaPlaylist _playlist = null!;

    private TimeSpan _position;

    [Params(132, 1200, 14400, 100800, 1000000)]
    public int SegmentCount { get; set; }

    [Params(
        SearchPosition.Beginning,
        SearchPosition.Middle,
        SearchPosition.End)]
    public SearchPosition Position { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var segmentDuration = TimeSpan.FromSeconds(6);

        var segments = new List<HlsSegment>(SegmentCount);

        var startTime = TimeSpan.Zero;

        for (int i = 0; i < SegmentCount; i++)
        {
            segments.Add(new HlsSegment(
                Index: i,
                SequenceNumber: i,
                Uri: $"segment_{i:D6}.ts",
                Duration: segmentDuration,
                StartTime: startTime));

            startTime += segmentDuration;
        }

        _playlist = new HlsMediaPlaylist(
            version: 3,
            targetDuration: segmentDuration,
            mediaSequence: 0,
            playlistType: HlsPlaylistType.Vod,
            hasEndList: true,
            segments: segments);

        int targetIndex = Position switch
        {
            SearchPosition.Beginning => 0,
            SearchPosition.Middle => SegmentCount / 2,
            SearchPosition.End => SegmentCount - 1,
            _ => throw new ArgumentOutOfRangeException()
        };

        _position =
            _playlist.Segments[targetIndex].StartTime
            + TimeSpan.FromSeconds(3);
    }

    [Benchmark]
    public HlsSegment? Search()
    {
        return _playlist.FindSegment(_position);
    }
}