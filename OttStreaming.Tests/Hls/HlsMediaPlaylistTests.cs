using OttStreaming.Server.Hls.Models;
using Xunit;

namespace OttStreaming.Tests.Hls;

public sealed class HlsMediaPlaylistTests
{
    private static HlsSegment[] CreateSegments()
    {
        return
        [
            new HlsSegment(
                0, 100, "segment_100.ts",
                TimeSpan.FromSeconds(6),
                TimeSpan.Zero),

            new HlsSegment(
                1, 101, "segment_101.ts",
                TimeSpan.FromSeconds(4),
                TimeSpan.FromSeconds(6)),

            new HlsSegment(
                2, 102, "segment_102.ts",
                TimeSpan.FromSeconds(8),
                TimeSpan.FromSeconds(10)),

            new HlsSegment(
                3, 103, "segment_103.ts",
                TimeSpan.FromSeconds(2),
                TimeSpan.FromSeconds(18))
        ];
    }

    private static HlsMediaPlaylist CreatePlaylist(
        HlsPlaylistType? playlistType = HlsPlaylistType.Vod,
        bool hasEndList = true,
        IReadOnlyList<HlsSegment>? segments = null)
    {
        return new HlsMediaPlaylist(
            version: 3,
            targetDuration: TimeSpan.FromSeconds(8),
            mediaSequence: 100,
            playlistType: playlistType,
            hasEndList: hasEndList,
            segments: segments ?? CreateSegments());
    }

    [Fact]
    public void Constructor_ShouldPreserveMetadata()
    {
        var playlist = CreatePlaylist();

        Assert.Equal(3, playlist.Version);
        Assert.Equal(
            TimeSpan.FromSeconds(8),
            playlist.TargetDuration);

        Assert.Equal(100L, playlist.MediaSequence);
        Assert.Equal(HlsPlaylistType.Vod, playlist.PlaylistType);
        Assert.True(playlist.HasEndList);
        Assert.Equal(4, playlist.Segments.Count);
    }

    [Fact]
    public void Duration_ShouldReturnTotalDuration()
    {
        var playlist = CreatePlaylist();

        Assert.Equal(
            TimeSpan.FromSeconds(20),
            playlist.Duration);
    }

    [Fact]
    public void Duration_ShouldReturnZeroWhenEmpty()
    {
        var playlist = CreatePlaylist(segments: []);

        Assert.Equal(TimeSpan.Zero, playlist.Duration);
    }

    [Theory]
    [InlineData(HlsPlaylistType.Vod, true, true, false, false)]
    [InlineData(HlsPlaylistType.Event, false, false, true, true)]
    [InlineData(HlsPlaylistType.Event, true, false, true, false)]
    [InlineData(null, false, false, false, true)]
    [InlineData(null, true, false, false, false)]
    public void PlaylistFlags_ShouldReflectMetadata(
        HlsPlaylistType? playlistType,
        bool hasEndList,
        bool expectedVod,
        bool expectedEvent,
        bool expectedLive)
    {
        var playlist = CreatePlaylist(
            playlistType,
            hasEndList);

        Assert.Equal(expectedVod, playlist.IsVod);
        Assert.Equal(expectedEvent, playlist.IsEvent);
        Assert.Equal(expectedLive, playlist.IsLive);
    }

    [Fact]
    public void Segments_ShouldBeIndependentOfSourceCollection()
    {
        var segments = CreateSegments();
        var original = segments[0];

        var playlist = CreatePlaylist(segments: segments);

        segments[0] = original with
        {
            Uri = "modified.ts"
        };

        Assert.Equal(original, playlist.Segments[0]);
    }

    [Fact]
    public void Segments_ShouldNotAllowModification()
    {
        var playlist = CreatePlaylist();

        var collection =
            Assert.IsAssignableFrom<IList<HlsSegment>>(
                playlist.Segments);

        Assert.True(collection.IsReadOnly);

        Assert.Throws<NotSupportedException>(() =>
        {
            collection[0] = collection[1];
        });
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(3, 0)]
    [InlineData(5.9999999, 0)]
    [InlineData(6, 1)]
    [InlineData(8, 1)]
    [InlineData(9.9999999, 1)]
    [InlineData(10, 2)]
    [InlineData(14, 2)]
    [InlineData(17.9999999, 2)]
    [InlineData(18, 3)]
    [InlineData(19, 3)]
    [InlineData(19.9999999, 3)]
    public void FindSegment_ShouldReturnCorrectSegment(
        double seconds,
        int expectedIndex)
    {
        var playlist = CreatePlaylist();
        var position = TimeSpan.FromSeconds(seconds);

        var segment = playlist.FindSegment(position);

        Assert.NotNull(segment);
        Assert.Equal(expectedIndex, segment.Index);
        Assert.Equal(100L + expectedIndex, segment.SequenceNumber);
        Assert.Same(playlist.Segments[expectedIndex], segment);
    }

    [Theory]
    [InlineData(-10)]
    [InlineData(-0.0000001)]
    [InlineData(20)]
    [InlineData(20.0000001)]
    [InlineData(100)]
    public void FindSegment_ShouldReturnNullForInvalidPosition(
        double seconds)
    {
        var playlist = CreatePlaylist();

        var segment = playlist.FindSegment(
            TimeSpan.FromSeconds(seconds));

        Assert.Null(segment);
    }

    [Fact]
    public void FindSegment_ShouldReturnNullWhenEmpty()
    {
        var playlist = CreatePlaylist(segments: []);

        Assert.Null(playlist.FindSegment(TimeSpan.Zero));
    }

    [Fact]
    public void FindSegment_ShouldRespectExactTickBoundaries()
    {
        var playlist = CreatePlaylist();
        var tick = TimeSpan.FromTicks(1);

        foreach (var segment in playlist.Segments)
        {
            Assert.Same(
                segment,
                playlist.FindSegment(segment.StartTime));

            Assert.Same(
                segment,
                playlist.FindSegment(segment.EndTime - tick));
        }

        Assert.Null(
            playlist.FindSegment(playlist.Duration));
    }
}