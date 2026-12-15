using Xunit;

namespace RegForge.Tests;

/// <summary>Invoke the real CLI with isolated files and serialize its process-wide logging.</summary>
[CollectionDefinition("CLI publication", DisableParallelization = true)]
public sealed class CliPublicationCollection { }

/// <summary>Check observable results at the command boundary, including failures before publication.</summary>
[Collection("CLI publication")]
public sealed class CliPublicationTests : IDisposable
{
    private readonly DirectoryInfo _dir = Directory.CreateTempSubdirectory("regforge-cli-");
    private string Input => Path.Combine(_dir.FullName, "input.rfg");
    private string Output => Path.Combine(_dir.FullName, "out");

    public CliPublicationTests() => File.WriteAllText(Input, EndianMatrix.Source(32, true, false, true));

    [Theory]
    [InlineData("--emti json")]
    [InlineData("--emit json,")]
    [InlineData("-e ,")]
    [InlineData("--emit json,unknown")]
    [InlineData("--emit --debug")]
    [InlineData("--bit-packing bad")]
    [InlineData("--param bogus")]
    [InlineData("--packing-mode bogus")]
    [InlineData("--param KEY=0x10000000000000000")]
    [InlineData("--out-rtl")]
    [InlineData("--diagnostics-format typo")]
    [InlineData("--packing-report file --packing-mode fast")]
    [InlineData("--preserve-layout old --locked-layout lock")]
    public void InvalidGenerationPreservesPreviouslyPublishedBytes(string options)
    {
        Directory.CreateDirectory(Output);
        string previous = Path.Combine(Output, "previous.txt");
        File.WriteAllText(previous, "keep");
        foreach (string command in new[] { "generate", "gen", "audit" })
        {
            Assert.Equal(1, Cli.Program.Main([command, Input, "-o", Output, .. options.Split(' ')]));
            Assert.Equal(previous, Assert.Single(Directory.EnumerateFiles(Output, "*", SearchOption.AllDirectories)));
            Assert.Equal("keep", File.ReadAllText(previous));
        }
    }

    [Fact]
    public void AuditingDoesNotPublishAndGenerationFeedsHost()
    {
        Assert.Equal(0, Cli.Program.Main(["audit", Input, "-o", Output, "--emit", "json"]));
        Assert.False(Directory.Exists(Output));
        Assert.Equal(0, Cli.Program.Main(["gen", Input, "-o", Output, "-e", "json",
            "--diagnostics-format", "json"]));
        string manifest = Assert.Single(Directory.EnumerateFiles(Output, "*.regmap.json", SearchOption.AllDirectories));
        var map = Hse.RegMapManifest.LoadFromFile(manifest);
        using var client = new Hse.RegForgeClient(map, new Hse.InMemorySimTransport(map));
        Assert.Equal(0x4536271AUL, client.DumpAll()["DATA"]);
        Assert.Equal(0, Cli.Program.Main(["hse", manifest, "--sim", "--ping", "--health", "--dump"]));
    }

    [Theory]
    [InlineData("inspect")]
    [InlineData("info")]
    [InlineData("validate")]
    [InlineData("check")]
    public void ValidationAndInspectionReportMalformedInput(string command)
    {
        Assert.Equal(0, Cli.Program.Main([command, Input]));
        File.WriteAllText(Input, "@regblock(");
        Assert.NotEqual(0, Cli.Program.Main([command, Input]));
    }

    [Theory]
    [InlineData("--md")]
    [InlineData("--markdown")]
    public void AbiDiffSignalsRelocation(string format)
    {
        string edited = Path.Combine(_dir.FullName, "new.rfg");
        string source = File.ReadAllText(Input);
        Assert.Equal(0, Cli.Program.Main(["diff", Input, Input]));
        File.WriteAllText(edited, source.Replace("offset = 0x00", "offset = 0x04"));
        Assert.NotEqual(source, File.ReadAllText(edited));
        Assert.Equal(3, Cli.Program.Main(["diff", Input, edited, format]));
    }

    [Fact]
    public void InitCreatesAValidDesignAndPreservesEdits()
    {
        string scaffold = Path.Combine(_dir.FullName, "starter.rfg");
        Assert.Equal(0, Cli.Program.Main(["init", "starter", "-o", scaffold]));
        Assert.Equal(0, Cli.Program.Main(["validate", scaffold]));
        File.AppendAllText(scaffold, "\n// design in progress");
        byte[] edited = File.ReadAllBytes(scaffold);
        Assert.Equal(1, Cli.Program.Main(["init", "starter", "--out", scaffold]));
        Assert.Equal(edited, File.ReadAllBytes(scaffold));
    }

    [Theory]
    [InlineData("optimal")]
    [InlineData("fast")]
    public void PackingPublishesOnlyAValidNewProposal(string mode)
    {
        string proposal = Path.Combine(_dir.FullName, "packed.rfg");
        string root = Environment.GetEnvironmentVariable("REGFORGE_CONTRACT_ROOT")
            ?? Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../.."));
        string sensor = Path.Combine(root, "examples", "packing", "sensor.json");
        Assert.True(File.Exists(sensor));
        Assert.Equal(2, Cli.Program.Main(["pack", Input, "-o", proposal, "--packing-mode", mode]));
        Assert.False(File.Exists(proposal));
        Assert.Equal(0, Cli.Program.Main(["pack", sensor, "-o", proposal, "--packing-mode", mode]));
        Assert.Equal(0, Cli.Program.Main(["validate", proposal]));
        byte[] published = File.ReadAllBytes(proposal);
        Assert.Equal(1, Cli.Program.Main(["pack", sensor, "-o", proposal]));
        Assert.Equal(published, File.ReadAllBytes(proposal));
    }

    public void Dispose() => _dir.Delete(recursive: true);
}
