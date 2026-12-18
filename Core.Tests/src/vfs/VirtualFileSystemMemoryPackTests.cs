using GlimmerWorks.Core.Cache;
using GlimmerWorks.Core.Vfs;
using GlimmerWorks.Core.Vfs.Providers;
using Xunit;

namespace GlimmerWorks.CoreTests.Vfs;

public class VirtualFileSystemMemoryPackTests : IDisposable
{
    private readonly string _rootPath;
    private readonly VirtualFileSystem _virtualFileSystem = new();

    public VirtualFileSystemMemoryPackTests()
    {
        _rootPath = Path.Combine(
            Path.GetTempPath(),
            "GlimmerWorks.CoreTests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_rootPath);
        _virtualFileSystem.AddFileSystemProvider(new LocalFileSystemProvider(_rootPath));
    }

    /// <summary>
    /// <para>Verifies that a MemoryPack object written to a save file can be read back intact.</para>
    /// <para>验证写入存档文件的 MemoryPack 对象可以完整读回。</para>
    /// </summary>
    [Fact]
    public void WriteAndReadMemoryPack_RoundTripsObject()
    {
        var directory = new VirtualPath("saves");
        Assert.True(_virtualFileSystem.Mkdir(directory));
        var path = new VirtualPath("saves", "slot.bin");
        var entry = new CacheEntry
        {
            LastWriteTimeUtc = new DateTime(2026, 1, 2, 3, 4, 5, DateTimeKind.Utc),
            Size = 12,
            Blake3 = [1, 2, 3, 4],
            AssetsPackId = "core",
            Data = [9, 8, 7]
        };

        Assert.True(_virtualFileSystem.WriteMemoryPack(path, entry));
        Assert.True(_virtualFileSystem.FileExists(path));

        var loaded = _virtualFileSystem.ReadMemoryPack<CacheEntry>(path);
        Assert.NotNull(loaded);
        Assert.Equal(entry.LastWriteTimeUtc, loaded.LastWriteTimeUtc);
        Assert.Equal(entry.Size, loaded.Size);
        Assert.Equal(entry.Blake3, loaded.Blake3);
        Assert.Equal(entry.AssetsPackId, loaded.AssetsPackId);
        Assert.Equal(entry.Data, loaded.Data);
    }

    /// <summary>
    /// <para>Verifies that reading a missing save file returns the default value.</para>
    /// <para>验证读取不存在的存档文件时返回默认值。</para>
    /// </summary>
    [Fact]
    public void ReadMemoryPack_MissingFile_ReturnsDefault()
    {
        var loaded = _virtualFileSystem.ReadMemoryPack<CacheEntry>(new VirtualPath("missing.bin"));

        Assert.Null(loaded);
    }

    /// <summary>
    /// <para>Verifies that raw bytes can be written, read and deleted through the virtual file system.</para>
    /// <para>验证可以通过虚拟文件系统写入、读取和删除原始字节。</para>
    /// </summary>
    [Fact]
    public void WriteReadAndDeleteBytes_Works()
    {
        var path = new VirtualPath("save.dat");
        var bytes = new byte[] { 10, 20, 30 };

        Assert.True(_virtualFileSystem.WriteAllBytes(path, bytes));
        Assert.Equal(bytes, _virtualFileSystem.ReadAllBytes(path));
        Assert.True(_virtualFileSystem.Delete(path));
        Assert.False(_virtualFileSystem.FileExists(path));
    }

    public void Dispose()
    {
        if (Directory.Exists(_rootPath))
        {
            Directory.Delete(_rootPath, true);
        }
    }
}
