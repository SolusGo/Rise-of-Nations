using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using Sovereign.Core;

internal static partial class AgesChecks
{
    // Compare the archive in the exported Windows game with the one tested
    // by the runner. Read the CLI resource directory without loading game code.
    private static void CheckPackage(string file)
    {
        Simulation.KnowledgeTrial.VerifySource();
        const string key="Sovereign.ages.json";
        using var baseline=typeof(AgeBook).Assembly.GetManifestResourceStream(key)
            ??throw new InvalidDataException("Missing runner catalogue");
        using var stream=File.OpenRead(file);
        using var pe=new PEReader(stream);
        var directory=pe.PEHeaders.CorHeader!.ResourcesDirectory;
        var meta=pe.GetMetadataReader();
        var item=meta.ManifestResources.Select(h=>meta.GetManifestResource(h)).Single(r=>meta.GetString(r.Name)==key);
        Check(item.Implementation.IsNil,"The game refers to an external catalogue");
        int start=checked(directory.RelativeVirtualAddress+(int)item.Offset);
        var reader=pe.GetSectionData(start).GetReader();
        int length=reader.ReadInt32();
        Check(length==baseline.Length,"Catalogue length changed");
        byte[] expected=new byte[length];baseline.ReadExactly(expected);
        Check(reader.ReadBytes(length).SequenceEqual(expected),"Packaged catalogue differs from the tested catalogue");
        Console.WriteLine($"Verified {length} bytes of embedded game data for {AgeBook.Current.Technologies.Length} technologies in the Windows export.");
    }
}
