namespace SoloDevVault.Tests.ChildProcess;

public sealed class ChildProcessSourceConstraintsTests
{
    [Fact]
    public void ChildProcessFolder_DoesNotReferenceForbiddenApis()
    {
        var repoRoot = FindRepoRoot();
        var childProcessDir = Path.Combine(repoRoot, "src", "SoloDevVault", "ChildProcess");
        var sources = Directory.GetFiles(childProcessDir, "*.cs", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(sources);

        var combined = string.Join('\n', sources.Select(File.ReadAllText));

        Assert.DoesNotContain("Kill(", combined);
        Assert.DoesNotContain("cmd.exe", combined);
        Assert.DoesNotContain("SetEnvironmentVariable", combined);
        Assert.DoesNotContain("RedirectStandardOutput", combined);
        Assert.DoesNotContain("RedirectStandardError", combined);
        Assert.DoesNotContain("RedirectStandardInput", combined);
        Assert.DoesNotContain("solo-vault.json", combined);
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir is not null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "SoloDevVault.slnx")))
            {
                return dir.FullName;
            }

            dir = dir.Parent;
        }

        throw new InvalidOperationException("Could not locate repository root.");
    }
}
