namespace SoloDevVault.Tests.Run;

public sealed class RunCommandSourceConstraintsTests
{
    [Fact]
    public void RunFolder_DoesNotReferenceForbiddenApis()
    {
        var repoRoot = FindRepoRoot();
        var runDir = Path.Combine(repoRoot, "src", "SoloDevVault", "Run");
        var sources = Directory.GetFiles(runDir, "*.cs", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(sources);

        var combined = string.Join('\n', sources.Select(File.ReadAllText));

        Assert.DoesNotContain("SetEnvironmentVariable", combined);
        Assert.DoesNotContain("Kill(", combined);
        Assert.DoesNotContain("CancelKeyPress", combined);
        Assert.DoesNotContain("DefaultAzureCredential", combined);
        Assert.DoesNotContain("catch (Exception", combined);
        Assert.DoesNotContain("Exception.Message", combined);
    }

    [Fact]
    public void CliProgram_ConstructsRequiredSecretReaderWithPublicConstructorOnly()
    {
        var repoRoot = FindRepoRoot();
        var programPath = Path.Combine(repoRoot, "src", "SoloDevVault.Cli", "Program.cs");
        var text = File.ReadAllText(programPath);

        Assert.Contains("new RequiredSecretReader()", text);
        Assert.DoesNotContain("IRequiredSecretGateway", text);
        Assert.DoesNotContain("DefaultAzureCredential", text);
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
