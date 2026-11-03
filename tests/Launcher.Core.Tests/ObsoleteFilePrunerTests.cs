using System.Text;
using System.Text.Json;
using Launcher.Core;
using Xunit;

namespace Launcher.Core.Tests;

/// <summary>
/// Clean-up of files a newer manifest dropped: what gets deleted, what must never
/// be deleted, and when the clean-up must not run at all.
/// </summary>
public sealed class ObsoleteFilePrunerTests : IDisposable
{
    private readonly string _clientDir = Directory.CreateTempSubdirectory("pruner-test-").FullName;

    /// <summary>Removes the temporary client directory.</summary>
    public void Dispose() => Directory.Delete(_clientDir, recursive: true);

    [Fact]
    public async Task Update_DeletesFileDroppedFromManifest()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["Data/UI/old-style.rcss"] = Bytes("style") });

        var result = await UpdateAsync(new() { ["Main.exe"] = Bytes("client") });

        Assert.Equal(0, result.UpdatedFileCount);
        Assert.Equal(1, result.RemovedFileCount);
        Assert.False(result.WasUpToDate);
        Assert.False(File.Exists(Local("Data/UI/old-style.rcss")));
        Assert.True(File.Exists(Local("Main.exe")));
    }

    [Fact]
    public async Task Update_IsUpToDateOnceLeftoversAreGone()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["old.dat"] = Bytes("old") });
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client") });

        var result = await UpdateAsync(new() { ["Main.exe"] = Bytes("client") });

        Assert.True(result.WasUpToDate);
    }

    [Fact]
    public async Task Update_RemovesDirectoriesLeftEmpty()
    {
        await UpdateAsync(new()
        {
            ["Main.exe"] = Bytes("client"),
            ["Data/Old/Deep/a.dat"] = Bytes("a"),
            ["Data/keep.dat"] = Bytes("keep"),
        });

        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["Data/keep.dat"] = Bytes("keep") });

        Assert.False(Directory.Exists(Local("Data/Old")));
        Assert.True(Directory.Exists(Local("Data")));
    }

    [Fact]
    public async Task Update_NeverTouchesFilesTheManifestNeverListed()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["old.dat"] = Bytes("old") });
        WriteLocal("config.ini", "player settings");
        WriteLocal("Screenshots/shot.jpg", "picture");
        WriteLocal("launcher.local.json", "{}");

        await UpdateAsync(new() { ["Main.exe"] = Bytes("client") });

        Assert.True(File.Exists(Local("config.ini")));
        Assert.True(File.Exists(Local("Screenshots/shot.jpg")));
        Assert.True(File.Exists(Local("launcher.local.json")));
    }

    [Fact]
    public async Task Update_KeepsProtectedFileEvenIfAnOldManifestListedIt()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["config.ini"] = Bytes("shipped by mistake") });

        await UpdateAsync(new() { ["Main.exe"] = Bytes("client") });

        Assert.True(File.Exists(Local("config.ini")));
    }

    [Fact]
    public async Task Update_DoesNotCleanUpWhenDownloadFails()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("v1"), ["old.dat"] = Bytes("old") });
        var source = new FakePatchSource(new() { ["Main.exe"] = Bytes("v2") });
        source.CorruptPaths.Add("Main.exe");

        await Assert.ThrowsAsync<UpdateException>(() => new ClientUpdater(source, _clientDir).UpdateAsync());

        Assert.True(File.Exists(Local("old.dat")));
    }

    [Fact]
    public async Task Update_SkipsCleanUpWhenManifestIsEmpty()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client") });

        await UpdateAsync([]);

        Assert.True(File.Exists(Local("Main.exe")));
    }

    [Fact]
    public async Task Update_SkipsCleanUpWhenItWouldRemoveMoreThanItKeeps()
    {
        await UpdateAsync(new() { ["a.dat"] = Bytes("a"), ["b.dat"] = Bytes("b"), ["c.dat"] = Bytes("c") });

        await UpdateAsync(new() { ["other.dat"] = Bytes("other") });

        Assert.True(File.Exists(Local("a.dat")));
        Assert.True(File.Exists(Local("b.dat")));
        Assert.True(File.Exists(Local("c.dat")));
    }

    [Fact]
    public async Task Update_DoesNotDeleteFileRenamedOnlyInCase()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["Data/Item.bmd"] = Bytes("items") });

        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["Data/item.bmd"] = Bytes("items") });

        // On Windows both names are the same file - deleting the old one would wipe the new one.
        Assert.True(File.Exists(Local("Data/item.bmd")));
    }

    [Fact]
    public async Task Update_ReportsCleaningUpBeforeCompleted()
    {
        await UpdateAsync(new() { ["Main.exe"] = Bytes("client"), ["old.dat"] = Bytes("old") });
        var reports = new List<UpdateProgress>();

        await new ClientUpdater(new FakePatchSource(new() { ["Main.exe"] = Bytes("client") }), _clientDir)
            .UpdateAsync(new Progress<UpdateProgress>(reports.Add));

        // Progress<T> marshals asynchronously; give queued callbacks a moment to drain.
        await Task.Delay(50);
        var cleaning = Assert.Single(reports, r => r.Phase == UpdatePhase.CleaningUp);
        Assert.Equal("old.dat", cleaning.CurrentFile);
        Assert.Equal(UpdatePhase.Completed, reports[^1].Phase);
    }

    [Fact]
    public void FindObsoleteFiles_IgnoresPathsOutsideTheClient()
    {
        var outside = Path.Combine(Path.GetDirectoryName(_clientDir)!, Path.GetFileName(_clientDir) + "-outside.txt");
        File.WriteAllText(outside, "not ours");
        try
        {
            WriteCache("../" + Path.GetFileName(outside), "/etc/passwd", "Data/../../x.dat", "Data\\win.dat", "kept.dat", "gone.dat");
            var pruner = new ObsoleteFilePruner(_clientDir, LocalManifestCache.Load(_clientDir));

            var obsolete = pruner.FindObsoleteFiles(ManifestOf("kept.dat"));

            Assert.Equal(["gone.dat"], obsolete);
            Assert.True(File.Exists(outside));
        }
        finally
        {
            File.Delete(outside);
        }
    }

    [Fact]
    public void FindObsoleteFiles_NeverOffersTheRunningLauncher()
    {
        WriteCache("MyLauncher", "kept.dat");
        var launcherPath = Path.Combine(_clientDir, "MyLauncher");
        var pruner = new ObsoleteFilePruner(_clientDir, LocalManifestCache.Load(_clientDir), launcherPath);

        Assert.Empty(pruner.FindObsoleteFiles(ManifestOf("kept.dat")));
    }

    [Fact]
    public void Delete_TreatsAlreadyMissingFileAsDoneAndForgetsIt()
    {
        WriteCache("kept.dat", "gone.dat");
        var cache = LocalManifestCache.Load(_clientDir);
        var pruner = new ObsoleteFilePruner(_clientDir, cache);

        Assert.True(pruner.Delete("gone.dat"));
        Assert.DoesNotContain("gone.dat", cache.Paths);
    }

    /// <summary>Runs a full update against a patch source serving exactly <paramref name="files"/>.</summary>
    private Task<UpdateResult> UpdateAsync(Dictionary<string, byte[]> files) =>
        new ClientUpdater(new FakePatchSource(files), _clientDir).UpdateAsync();

    /// <summary>A manifest listing the given paths (hash and size do not matter here).</summary>
    private static Manifest ManifestOf(params string[] paths) =>
        new("test", DateTime.UtcNow, "", paths.Select(p => new ManifestFile(p, "hash", 1)).ToList());

    // Writes local-state.json directly, to simulate entries no real manifest would produce.
    private void WriteCache(params string[] paths)
    {
        var entries = paths.ToDictionary(p => p, _ => new LocalManifestCache.Entry(1, DateTime.UtcNow, "hash"));
        File.WriteAllText(Path.Combine(_clientDir, "local-state.json"), JsonSerializer.Serialize(entries));
    }

    /// <summary>Creates a file the player made, outside any manifest.</summary>
    private void WriteLocal(string relativePath, string content)
    {
        var full = Local(relativePath);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        File.WriteAllText(full, content);
    }

    /// <summary>Absolute path of a client-relative path.</summary>
    private string Local(string relativePath) =>
        Path.Combine(_clientDir, relativePath.Replace('/', Path.DirectorySeparatorChar));

    /// <summary>UTF-8 bytes of a test string.</summary>
    private static byte[] Bytes(string text) => Encoding.UTF8.GetBytes(text);
}
