using System.IO.Compression;
using System.Text.Json;
using Sovereign.Core;

internal static class CheckpointFile
{
    private const int Buffer = 32768;

    internal static long Write<T>(string path, T snapshot, bool compressed)
    {
        using var file = File.Create(path, Buffer);
        if (!compressed)
        {
            JsonSerializer.Serialize(file, snapshot, Balance.Json);
            return file.Position;
        }
        using var zip = new GZipStream(file, CompressionLevel.Fastest);
        using var writer = new CheckpointSink(zip, compare: false);
        JsonSerializer.Serialize(writer, snapshot, Balance.Json);
        return writer.Length;
    }

    internal static Simulation Read(string path, Balance rules, bool local = false) =>
        Simulation.LoadCheckpoint(rules, path, local);

    // SOVEREIGN writes Version as its first field. Only an explicit older
    // header permits comparing against a migrated reference. Anything else
    // must pass the original complete archive comparison.
    internal static int? LegacyVersion(string path)
    {
        using var input = Simulation.OpenCheckpointStream(path);
        Span<byte> prefix = stackalloc byte[256];
        int size = input.ReadAtLeast(prefix, prefix.Length, throwOnEndOfStream: false);
        var json = new Utf8JsonReader(prefix[..size], isFinalBlock: false, state: default);
        return json.Read() && json.TokenType == JsonTokenType.StartObject &&
            json.Read() && json.TokenType == JsonTokenType.PropertyName && json.ValueTextEquals("Version") &&
            json.Read() && json.TokenType == JsonTokenType.Number && json.TryGetInt32(out int version) &&
            version is >= 1 and < Simulation.SaveVersion ? version : null;
    }

    // Compare uncompressed bytes in bounded chunks, including any surplus
    // after the final JSON token. Never retain the full archive as a string.
    internal static bool Matches<T>(string path, T snapshot)
    {
        using var input = Simulation.OpenCheckpointStream(path);
        return Matches(input, snapshot);
    }

    internal static bool Matches<T>(Stream input, T snapshot)
    {
        using var verifier = new CheckpointSink(input, compare: true);
        JsonSerializer.Serialize(verifier, snapshot, Balance.Json);
        return verifier.Equal && input.ReadByte() == -1;
    }

    private sealed class CheckpointSink(Stream stream, bool compare) : Stream
    {
        private readonly byte[] _buffer = compare ? new byte[Buffer] : [];
        private long _written;
        public bool Equal { get; private set; } = true;

        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));
        public override void Write(ReadOnlySpan<byte> data)
        {
            _written += data.Length;
            if (!compare)
            {
                stream.Write(data);
                return;
            }
            while (Equal && !data.IsEmpty)
            {
                int count = Math.Min(data.Length, Buffer);
                int read = stream.ReadAtLeast(_buffer.AsSpan(0, count), count, throwOnEndOfStream: false);
                Equal = read == count && data[..count].SequenceEqual(_buffer.AsSpan(0, count));
                data = data[count..];
            }
        }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => _written;
        public override long Position { get => Length; set => throw new NotSupportedException(); }
        public override void Flush() { if (!compare) stream.Flush(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
