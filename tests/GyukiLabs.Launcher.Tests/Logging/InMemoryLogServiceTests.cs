using GyukiLabs.Launcher.Core.Logging;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Logging;

public sealed class InMemoryLogServiceTests
{
    [Fact]
    public async Task GetRecentAsync_ReturnsEmptyList_WhenNoEntries()
    {
        var service = new InMemoryLogService();
        var result = await service.GetRecentAsync(10);
        Assert.Empty(result);
    }

    [Fact]
    public async Task WriteAsync_Then_GetRecentAsync_ReturnsLastEntries()
    {
        var service = new InMemoryLogService();
        await service.WriteAsync(new LogEntry { Level = "Info", Source = "Test", Message = "first" });
        await service.WriteAsync(new LogEntry { Level = "Error", Source = "Test", Message = "second" });

        var entries = await service.GetRecentAsync(10);
        Assert.Equal(2, entries.Count);
        Assert.Contains(entries, e => e.Message == "second");
    }

    [Fact]
    public async Task ClearAsync_RemovesAllEntries()
    {
        var service = new InMemoryLogService();
        await service.WriteAsync(new LogEntry { Message = "first" });
        await service.ClearAsync();
        var entries = await service.GetRecentAsync(10);
        Assert.Empty(entries);
    }
}
