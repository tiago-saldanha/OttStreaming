using System.Globalization;
using OttStreaming.Server.Hls.Models;

namespace OttStreaming.Server.Hls;

public sealed class HlsPlaylistParser
{
    public HlsMediaPlaylist Parse(string content)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(content);

        using var reader = new StringReader(content);

        var header = reader.ReadLine();

        if (header != "#EXTM3U")
            throw new FormatException("Invalid HLS playlist header.");

        var version = 1;
        TimeSpan? targetDuration = null;
        long mediaSequence = 0;
        HlsPlaylistType? playlistType = null;
        var hasEndList = false;

        var segments = new List<HlsSegment>();

        var currentStartTime = TimeSpan.Zero;
        TimeSpan? pendingDuration = null;

        string? rawLine;

        while ((rawLine = reader.ReadLine()) is not null)
        {
            var line = rawLine.Trim();

            if (string.IsNullOrWhiteSpace(line))
                continue;

            if (line.StartsWith("#EXT-X-VERSION:"))
            {
                version = int.Parse(
                    GetTagValue(line),
                    CultureInfo.InvariantCulture);

                continue;
            }

            if (line.StartsWith("#EXT-X-TARGETDURATION:"))
            {
                var seconds = int.Parse(
                    GetTagValue(line),
                    CultureInfo.InvariantCulture);

                targetDuration = TimeSpan.FromSeconds(seconds);

                continue;
            }

            if (line.StartsWith("#EXT-X-MEDIA-SEQUENCE:"))
            {
                mediaSequence = long.Parse(
                    GetTagValue(line),
                    CultureInfo.InvariantCulture);

                continue;
            }

            if (line.StartsWith("#EXT-X-PLAYLIST-TYPE:"))
            {
                playlistType = GetTagValue(line) switch
                {
                    "VOD" => HlsPlaylistType.Vod,
                    "EVENT" => HlsPlaylistType.Event,
                    _ => throw new FormatException(
                        "Invalid HLS playlist type.")
                };

                continue;
            }

            if (line == "#EXT-X-ENDLIST")
            {
                hasEndList = true;
                continue;
            }

            if (line.StartsWith("#EXTINF:"))
            {
                if (pendingDuration is not null)
                    throw new FormatException(
                        "Missing segment URI.");

                var value = GetTagValue(line)
                    .Split(',')[0];

                var seconds = double.Parse(
                    value,
                    CultureInfo.InvariantCulture);

                if (!double.IsFinite(seconds) || seconds <= 0)
                    throw new FormatException(
                        "Invalid segment duration.");

                pendingDuration = TimeSpan.FromSeconds(seconds);

                continue;
            }

            if (line.StartsWith('#'))
                continue;

            if (pendingDuration is not { } duration)
                throw new FormatException(
                    "Segment URI without EXTINF.");

            var segment = new HlsSegment(
                Index: segments.Count,
                SequenceNumber: checked(mediaSequence + segments.Count),
                Uri: line,
                Duration: duration,
                StartTime: currentStartTime);

            segments.Add(segment);

            currentStartTime += duration;

            pendingDuration = null;
        }

        if (pendingDuration is not null)
            throw new FormatException("Missing segment URI.");

        if (targetDuration is null || targetDuration <= TimeSpan.Zero)
            throw new FormatException(
                "Missing or invalid target duration.");

        return new HlsMediaPlaylist(
            version,
            targetDuration.Value,
            mediaSequence,
            playlistType,
            hasEndList,
            segments);
    }

    private static string GetTagValue(string line)
    {
        var separatorIndex = line.IndexOf(':');

        return line[(separatorIndex + 1)..];
    }
}