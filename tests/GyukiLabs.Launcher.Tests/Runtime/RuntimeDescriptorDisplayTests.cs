using GyukiLabs.Launcher.Core.Runtime;
using Xunit;

namespace GyukiLabs.Launcher.Tests.Runtime;

public sealed class RuntimeDescriptorDisplayTests
{
    [Theory]
    [InlineData("0.0.0", "not stated in victory.exe")]
    [InlineData("", "not stated in victory.exe")]
    [InlineData("2026.12.1.4", "2026.12.1.4")]
    public void DisplayVersion_NamesAMissingVersionInsteadOfShowingZero(string version, string expected) =>
        Assert.Equal(expected, new RuntimeDescriptor { Version = version }.DisplayVersion);
}
