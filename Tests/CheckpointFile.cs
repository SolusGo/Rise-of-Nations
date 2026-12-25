using System.IO.Compression;
using System.Text;

internal static class CheckpointFile
{
    private const int Buffer = 32768;
    private static readonly UTF8Encoding Utf8 = new(false, true);

    internal static void Write(string path, string snapshot, bool compressed)
    {
        if (!compressed) { File.WriteAllText(path, snapshot); return; }
        using var file = File.Create(path, Buffer);
        using var zip = new GZipStream(file, CompressionLevel.Fastest);
        using var text = new StreamWriter(zip, Utf8, Buffer);
        text.Write(snapshot);
    }

    private static StreamReader Open(string path)
    {
        bool zip = path.EndsWith(".gz", StringComparison.OrdinalIgnoreCase) ||
            path.EndsWith(".gz.tmp", StringComparison.OrdinalIgnoreCase);
        var file = File.OpenRead(path);
        return new StreamReader(zip ? new GZipStream(file, CompressionMode.Decompress) : file, Utf8, true, Buffer);
    }

    internal static string Read(string path)
    {
        using var text = Open(path);
        return text.ReadToEnd();
    }

    // Compare the entire staged stream before publishing. Avoid keeping another
    // full UTF-16 copy alive while reloading and serialising the simulation.
    internal static bool Matches(string path, string snapshot)
    {
        using var text = Open(path);
        var buffer = new char[Buffer];
        int position = 0, length;
        while ((length = text.Read(buffer)) > 0)
        {
            if (length > snapshot.Length - position ||
                !snapshot.AsSpan(position, length).SequenceEqual(buffer.AsSpan(0, length))) return false;
            position += length;
        }
        return position == snapshot.Length;
    }
}
