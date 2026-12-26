namespace Sovereign.Core;

// Only command-line tests create these directories. A live session holds its
// ledger open exclusively. After a crash the next test can reclaim its slots.
internal sealed class TestSaveWorkspace : IDisposable
{
    private const string Ledger = ".automatic-slots";
    private readonly FileStream _lease;
    private readonly HashSet<Guid> _tracked = [];
    internal string Folder { get; }

    internal TestSaveWorkspace(string userRoot)
    {
        string root = Path.Combine(userRoot, "test-sessions");
        Directory.CreateDirectory(root);
        if (IsLink(root)) throw new IOException("The test save directory must be local.");
        foreach (string path in Directory.EnumerateDirectories(root))
            if (Guid.TryParseExact(Path.GetFileName(path), "N", out _)) Reclaim(path);

        Folder = Path.Combine(root, Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(Folder);
        _lease = File.Open(Path.Combine(Folder, Ledger), FileMode.CreateNew, FileAccess.Write, FileShare.None);
    }

    internal void Track(SaveSlot slot)
    {
        if (slot.Kind != SaveSlotKind.Automatic || !_tracked.Add(slot.Id)) return;
        _lease.Write(slot.Id.ToByteArray());
        _lease.Flush();
    }

    private static bool IsLink(string path) => (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0;

    private static void Reclaim(string folder)
    {
        string path = Path.Combine(folder, Ledger);
        try
        {
            if (IsLink(folder) || !File.Exists(path) || IsLink(path)) return;
            using (var file = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.None))
            {
                if (file.Length % 16 != 0) return;
                var saves = new CampaignSaves(folder);
                Span<byte> buffer = stackalloc byte[16];
                while (file.Position < file.Length)
                {
                    file.ReadExactly(buffer);
                    var id = new Guid(buffer);
                    if (id != Guid.Empty) saves.Delete(id);
                }
            }
            File.Delete(path);
            if (!Directory.EnumerateFileSystemEntries(folder).Any()) Directory.Delete(folder);
        }
        catch (IOException) { } // In use by another run or already reclaimed.
        catch (UnauthorizedAccessException) { } // Leave locked files for a later run.
    }

    public void Dispose()
    {
        _lease.Dispose();
        Reclaim(Folder);
    }
}
