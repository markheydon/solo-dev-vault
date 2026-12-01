namespace SoloVault.Tests;

public sealed class PlaceholderTests
{
    [Fact]
    public void Placeholder_IsScaffold_Expected()
    {
        Assert.True(Placeholder.IsScaffold);
    }
}
