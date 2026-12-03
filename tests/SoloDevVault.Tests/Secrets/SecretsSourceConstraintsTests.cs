namespace SoloDevVault.Tests.Secrets;

public sealed class SecretsSourceConstraintsTests
{
    [Fact]
    public void SecretsFolder_DoesNotReferenceForbiddenApis()
    {
        var repoRoot = FindRepoRoot();
        var secretsDir = Path.Combine(repoRoot, "src", "SoloDevVault", "Secrets");
        var sources = Directory.GetFiles(secretsDir, "*.cs", SearchOption.TopDirectoryOnly);
        Assert.NotEmpty(sources);

        var combined = string.Join('\n', sources.Select(File.ReadAllText));

        Assert.DoesNotContain("DefaultAzureCredential", combined);
        Assert.DoesNotContain("ManagedIdentityCredential", combined);
        Assert.DoesNotContain("ClientSecretCredential", combined);
        Assert.DoesNotContain("SetSecret", combined);
        Assert.DoesNotContain("solo-vault.json", combined);
        Assert.DoesNotContain("GetPropertiesOfSecrets", combined);
        Assert.DoesNotContain("GetDeletedSecret", combined);
        Assert.Contains("GetSecretAsync", combined);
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
