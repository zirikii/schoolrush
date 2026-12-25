using System.Runtime.InteropServices;
using System.Text;

namespace SchoolRush.Core;

/// <summary>The format fields of a PCM WAV file, read without decoding it.</summary>
public sealed record WavHeader(int Channels, int SampleRate, int BitsPerSample, long DataBytes)
{
    private const int PcmFormat = 1;

    public float Seconds => DataBytes / (float)(SampleRate * Channels * (BitsPerSample / 8));

    /// <summary>Returns null when the file is missing, unreadable, cut short or not 16-bit PCM.</summary>
    public static WavHeader? TryRead(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);
            return Read(reader, stream);
        }
        catch (IOException)
        {
            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return null;
        }
    }

    /// <summary>The sound itself, channels interleaved, or null when the header is not one we can play.</summary>
    public static short[]? TryReadSamples(string path)
    {
        try
        {
            if (!File.Exists(path)) return null;
            using var stream = File.OpenRead(path);
            using var reader = new BinaryReader(stream);
            // Reading the header leaves the stream at the first sample.
            return Read(reader, stream) is { } header ? MemoryMarshal.Cast<byte, short>(reader.ReadBytes((int)header.DataBytes)).ToArray() : null;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private static WavHeader? Read(BinaryReader reader, Stream stream)
    {
        if (Tag(reader) != "RIFF") return null;
        reader.ReadUInt32();
        if (Tag(reader) != "WAVE") return null;

        int channels = 0, sampleRate = 0, bits = 0;
        while (stream.Position + 8 <= stream.Length)
        {
            var id = Tag(reader);
            long size = reader.ReadUInt32();
            var next = stream.Position + size + (size & 1);
            if (id == "fmt ")
            {
                if (reader.ReadUInt16() != PcmFormat) return null;
                channels = reader.ReadUInt16();
                sampleRate = reader.ReadInt32();
                stream.Position += 6;
                bits = reader.ReadUInt16();
            }
            else if (id == "data")
            {
                var playable = size > 0 && stream.Position + size <= stream.Length &&
                    channels is 1 or 2 && sampleRate is >= 8000 and <= 48000 && bits == 16;
                return playable
                    ? new WavHeader(channels, sampleRate, bits, size)
                    : null;
            }
            stream.Position = next;
        }
        return null;
    }

    private static string Tag(BinaryReader reader) => Encoding.ASCII.GetString(reader.ReadBytes(4));
}
