using System.Globalization;
using OttStreaming.Server.Hls;
using OttStreaming.Server.Hls.Models;
using Xunit;

namespace OttStreaming.Tests.Hls;

public sealed class HlsPlaylistParserTests
{
    private readonly HlsPlaylistParser _parser = new();

    private const string VodPlaylist = """
        #EXTM3U
        #EXT-X-VERSION:3
        #EXT-X-TARGETDURATION:8
        #EXT-X-MEDIA-SEQUENCE:100
        #EXT-X-PLAYLIST-TYPE:VOD
        #EXTINF:6.5,
        segment_100.ts
        #EXTINF:4.25,
        segment_101.ts
        #EXTINF:7.75,
        segment_102.ts
        #EXT-X-ENDLIST
        """;

    [Fact]
    public void Parse_ShouldReadVodMetadata()
    {
        var playlist = _parser.Parse(VodPlaylist);

        Assert.Equal(3, playlist.Version);
        Assert.Equal(
            TimeSpan.FromSeconds(8),
            playlist.TargetDuration);

        Assert.Equal(100L, playlist.MediaSequence);
        Assert.Equal(HlsPlaylistType.Vod, playlist.PlaylistType);
        Assert.True(playlist.HasEndList);
        Assert.True(playlist.IsVod);
        Assert.False(playlist.IsLive);
        Assert.Equal(3, playlist.Segments.Count);
    }

    [Fact]
    public void Parse_ShouldBuildSegmentTimeline()
    {
        var playlist = _parser.Parse(VodPlaylist);

        Assert.Collection(
            playlist.Segments,

            segment => AssertSegment(
                segment, 0, 100,
                "segment_100.ts", 0, 6.5),

            segment => AssertSegment(
                segment, 1, 101,
                "segment_101.ts", 6.5, 4.25),

            segment => AssertSegment(
                segment, 2, 102,
                "segment_102.ts", 10.75, 7.75));

        Assert.Equal(
            TimeSpan.FromSeconds(18.5),
            playlist.Duration);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Parse_ShouldReadEventPlaylist(bool hasEndList)
    {
        var content = """
            #EXTM3U
            #EXT-X-VERSION:3
            #EXT-X-TARGETDURATION:6
            #EXT-X-PLAYLIST-TYPE:EVENT
            #EXTINF:6,
            segment_000.ts
            """;

        if (hasEndList)
            content += "\n#EXT-X-ENDLIST";

        var playlist = _parser.Parse(content);

        Assert.True(playlist.IsEvent);
        Assert.False(playlist.IsVod);
        Assert.Equal(hasEndList, playlist.HasEndList);
        Assert.Equal(!hasEndList, playlist.IsLive);
    }

    [Fact]
    public void Parse_ShouldReadLivePlaylist()
    {
        const string content = """
            #EXTM3U
            #EXT-X-VERSION:3
            #EXT-X-TARGETDURATION:6
            #EXT-X-MEDIA-SEQUENCE:500
            #EXTINF:6,
            segment_500.ts
            #EXTINF:6,
            segment_501.ts
            """;

        var playlist = _parser.Parse(content);

        Assert.True(playlist.IsLive);
        Assert.False(playlist.HasEndList);
        Assert.Null(playlist.PlaylistType);
        Assert.Equal(500L, playlist.MediaSequence);
        Assert.Equal(500L, playlist.Segments[0].SequenceNumber);
        Assert.Equal(501L, playlist.Segments[1].SequenceNumber);
    }

    [Fact]
    public void Parse_ShouldApplyDefaultValues()
    {
        const string content = """
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            #EXTINF:6,
            segment_000.ts
            """;

        var playlist = _parser.Parse(content);

        Assert.Equal(1, playlist.Version);
        Assert.Equal(0L, playlist.MediaSequence);
        Assert.Null(playlist.PlaylistType);
        Assert.False(playlist.HasEndList);
        Assert.Equal(0L, playlist.Segments[0].SequenceNumber);
    }

    [Fact]
    public void Parse_ShouldIgnoreUnknownTagsAndComments()
    {
        const string content = """
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            # This is a comment
            #EXT-X-CUSTOM-TAG:VALUE

            #EXTINF:6,
            segment_000.ts
            #EXT-X-ENDLIST
            """;

        var playlist = _parser.Parse(content);

        Assert.Single(playlist.Segments);
        Assert.Equal(
            "segment_000.ts",
            playlist.Segments[0].Uri);
    }

    [Theory]
    [InlineData("\n")]
    [InlineData("\r\n")]
    public void Parse_ShouldSupportDifferentLineEndings(
        string lineEnding)
    {
        var content = VodPlaylist.ReplaceLineEndings(lineEnding);

        var playlist = _parser.Parse(content);

        Assert.Equal(3, playlist.Segments.Count);
        Assert.Equal(
            TimeSpan.FromSeconds(18.5),
            playlist.Duration);
    }

    [Theory]
    [InlineData("pt-BR")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public void Parse_ShouldBeCultureIndependent(
        string cultureName)
    {
        var originalCulture = CultureInfo.CurrentCulture;

        try
        {
            CultureInfo.CurrentCulture =
                CultureInfo.GetCultureInfo(cultureName);

            var playlist = _parser.Parse(VodPlaylist);

            Assert.Equal(
                TimeSpan.FromSeconds(6.5),
                playlist.Segments[0].Duration);

            Assert.Equal(
                TimeSpan.FromSeconds(18.5),
                playlist.Duration);
        }
        finally
        {
            CultureInfo.CurrentCulture = originalCulture;
        }
    }

    [Fact]
    public void Parse_ShouldPreserveSegmentUris()
    {
        const string content = """
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            #EXTINF:6,
            ../segments/segment_000.ts
            #EXTINF:6,
            https://example.com/segment_001.ts?token=abc
            #EXT-X-ENDLIST
            """;

        var playlist = _parser.Parse(content);

        Assert.Equal(
            "../segments/segment_000.ts",
            playlist.Segments[0].Uri);

        Assert.Equal(
            "https://example.com/segment_001.ts?token=abc",
            playlist.Segments[1].Uri);
    }

    [Fact]
    public void Parse_ShouldSupportTemporalSearch()
    {
        var playlist = _parser.Parse(VodPlaylist);

        var segment = playlist.FindSegment(
            TimeSpan.FromSeconds(11));

        Assert.NotNull(segment);
        Assert.Equal(2, segment.Index);
        Assert.Equal(102L, segment.SequenceNumber);
    }

    [Fact]
    public void Parse_ShouldRejectNullContent()
    {
        Assert.Throws<ArgumentNullException>(
            () => _parser.Parse(null!));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("\r\n")]
    public void Parse_ShouldRejectEmptyContent(string content)
    {
        Assert.Throws<ArgumentException>(
            () => _parser.Parse(content));
    }

    [Theory]
    [InlineData("INVALID")]
    [InlineData("#EXTM3U8")]
    [InlineData("#extm3u")]
    public void Parse_ShouldRejectInvalidHeader(string header)
    {
        var content = $"""
            {header}
            #EXT-X-TARGETDURATION:6
            #EXTINF:6,
            segment_000.ts
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("NaN")]
    [InlineData("Infinity")]
    [InlineData("invalid")]
    public void Parse_ShouldRejectInvalidSegmentDuration(
        string duration)
    {
        var content = $"""
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            #EXTINF:{duration},
            segment_000.ts
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    [Fact]
    public void Parse_ShouldRejectMissingSegmentUri()
    {
        const string content = """
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            #EXTINF:6,
            #EXT-X-ENDLIST
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    [Fact]
    public void Parse_ShouldRejectConsecutiveExtInfTags()
    {
        const string content = """
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            #EXTINF:6,
            #EXTINF:6,
            segment_000.ts
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    [Fact]
    public void Parse_ShouldRejectUriWithoutExtInf()
    {
        const string content = """
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            segment_000.ts
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    [Fact]
    public void Parse_ShouldRejectMissingTargetDuration()
    {
        const string content = """
            #EXTM3U
            #EXTINF:6,
            segment_000.ts
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1")]
    [InlineData("invalid")]
    public void Parse_ShouldRejectInvalidTargetDuration(
        string duration)
    {
        var content = $"""
            #EXTM3U
            #EXT-X-TARGETDURATION:{duration}
            #EXTINF:6,
            segment_000.ts
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    [Theory]
    [InlineData("LIVE")]
    [InlineData("UNKNOWN")]
    [InlineData("vod")]
    public void Parse_ShouldRejectInvalidPlaylistType(
        string playlistType)
    {
        var content = $"""
            #EXTM3U
            #EXT-X-TARGETDURATION:6
            #EXT-X-PLAYLIST-TYPE:{playlistType}
            #EXTINF:6,
            segment_000.ts
            """;

        Assert.Throws<FormatException>(
            () => _parser.Parse(content));
    }

    private static void AssertSegment(
        HlsSegment segment,
        int index,
        long sequenceNumber,
        string uri,
        double startTime,
        double duration)
    {
        Assert.Equal(index, segment.Index);
        Assert.Equal(sequenceNumber, segment.SequenceNumber);
        Assert.Equal(uri, segment.Uri);

        Assert.Equal(
            TimeSpan.FromSeconds(startTime),
            segment.StartTime);

        Assert.Equal(
            TimeSpan.FromSeconds(duration),
            segment.Duration);

        Assert.Equal(
            TimeSpan.FromSeconds(startTime + duration),
            segment.EndTime);
    }
}