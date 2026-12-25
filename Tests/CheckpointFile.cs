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

    private static Stream Open(string path)
    {
        bool zip = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".gz.tmp", StringComparison.OrdinalIgnoreCase);
        var file = File.OpenRead(path);
        return zip ? new GZipStream(file, CompressionMode.Decompress) : file;
    }

    internal static Simulation Read(string path, Balance rules, bool local = false)
    {
        using var stream = Open(path);
        return Simulation.LoadStream(rules, stream, local);
    }

    // Compare uncompressed bytes in bounded chunks, including any surplus
    // after the final JSON token. Never retain the full archive as a string.
    internal static bool Matches<T>(string path, T snapshot)
    {
        using var input = Open(path);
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
