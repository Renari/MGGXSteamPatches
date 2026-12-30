using var temp = new TempFolder();
var path = Path.Combine(temp.Directory.FullName, "test.neko");
byte[] stock = [0x91, 0xc2];
byte[] alternate = [0x91, 0xc3];

void Sync(bool enabled) => AssetFile.Sync(path, enabled);
void Expect(byte[] expected)
{
    if (!File.ReadAllBytes(path).SequenceEqual(expected))
        throw new Exception("Unexpected asset setting");
}

Sync(false);
Sync(true);
Expect(alternate);
File.Delete(path);
Sync(true);
Expect(alternate);
Sync(false);
if (File.Exists(path)) throw new Exception("Created file was not removed");

File.WriteAllBytes(path, stock);
Sync(false);
Expect(stock);
Sync(true);
Sync(true);
Expect(alternate);

// Simulate Steam verifying files while the setting is enabled.
File.WriteAllBytes(path, stock);
Sync(true);
Expect(alternate);
Sync(false);
Expect(stock);

// Preserve changes made before the plugin was installed.
File.WriteAllBytes(path, alternate);
Sync(true);
Sync(false);
Expect(alternate);

File.WriteAllBytes(path, [0xff]);
try
{
    Sync(true);
    throw new Exception("Accepted an unknown format");
}
catch (InvalidDataException) { }
Expect([0xff]);

sealed class TempFolder : IDisposable
{
    public DirectoryInfo Directory { get; } = System.IO.Directory.CreateTempSubdirectory();
    public void Dispose() => Directory.Delete(true);
}
