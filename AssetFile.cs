using System;
using System.IO;

internal static class AssetFile
{
    // MessagePack arrays containing one boolean. An empty backup records absence.
    static readonly byte[] Off = { 0x91, 0xc2 };
    static readonly byte[] On = { 0x91, 0xc3 };

    internal static string Sync(string path, bool enabled)
    {
        string backup = path + ".MGGXSteamPatches.original";
        bool saved = File.Exists(backup);
        if (!enabled && !saved) return "No ffs.neko changes to restore";

        var current = File.Exists(path) ? File.ReadAllBytes(path) : null;
        if (current != null && !current.AsSpan().SequenceEqual(Off) && !current.AsSpan().SequenceEqual(On))
            throw new InvalidDataException("Unrecognized file, left unchanged: " + path);

        var original = saved ? File.ReadAllBytes(backup) : current ?? Array.Empty<byte>();
        if (saved && original.Length != 0 && !original.AsSpan().SequenceEqual(Off))
            throw new InvalidDataException("Unrecognized backup: " + backup);

        if (enabled)
        {
            if (current.AsSpan().SequenceEqual(On)) return "ffs.neko already enabled";
            if (!saved) WriteAtomic(backup, original, false);
            WriteAtomic(path, On, current != null);
            return "Enabled ffs.neko";
        }

        if (original.Length == 0)
        {
            if (current.AsSpan().SequenceEqual(On)) File.Delete(path);
        }
        else if (!current.AsSpan().SequenceEqual(original))
            WriteAtomic(path, original, current != null);
        File.Delete(backup);
        return "Restored original ffs.neko setting";
    }

    static void WriteAtomic(string path, byte[] data, bool overwrite)
    {
        var temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            File.WriteAllBytes(temp, data);
            File.Move(temp, path, overwrite);
        }
        finally { File.Delete(temp); }
    }
}
