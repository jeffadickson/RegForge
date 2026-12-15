using System.Globalization;
using Xunit;

namespace RegForge.Tests;

/// <summary>Check the reviewed coverage goals independently of the generator and the VCD reader.</summary>
public sealed class WaveBinInventoryTests
{
    private const string Header = "block,id,label,baseline,classification,stimulus";
    private readonly record struct Goal(string Block, uint Id, string Label);

    [Fact]
    public void PublishedGoalsMatchReviewedInventory()
    {
        string root = WaveForgeTests.Root;
        string baseline = Path.Combine(root, "docs", "waveforge-bins.csv");
        string output = Path.Combine(root, "examples", "output");
        Assert.True(File.Exists(baseline), baseline);
        Assert.True(Directory.Exists(output), output);

        var expected = ReadBaseline(File.ReadAllLines(baseline), out int unhit);
        Assert.Equal(323, expected.Length);
        Assert.Equal(122, unhit);
        var benches = Directory.GetFiles(output, "*_tb.sv", SearchOption.AllDirectories);
        Assert.Equal(11, benches.Length);
        var actual = new List<Goal>();
        foreach (string file in benches)
        {
            var folder = Directory.GetParent(file)!;
            string block = folder.Parent!.Name;
            Assert.Equal("tb", folder.Name);
            Assert.Equal($"{block}_tb.sv", Path.GetFileName(file));
            actual.AddRange(Declarations(block, File.ReadLines(file)));
        }
        Compare(expected, actual);
    }

    // Equal totals can hide a changed goal. Exercise both a pure deletion and
    // changes which retain the original row count. IDs are local to each block.
    [Theory]
    [InlineData("", "Missing")]
    [InlineData("// RF_WF_BIN 100 READ_OK CHANGED", "Renamed")]
    [InlineData("// RF_WF_BIN 101 WRITE_OK CTRL", "Unexpected")]
    [InlineData("// RF_WF_BIN 1 READ_OK CTRL", "Duplicate")]
    public void RejectsInventoryDrift(string replacement, string diagnostic)
    {
        var expected = ReadBaseline([Header, "gpio,1,READ_ERR,hit,,", "gpio,100,READ_OK CTRL,unhit,,",
            "timer,1,READ_ERR,hit,,"], out _);
        var actual = Declarations("gpio", ["// RF_WF_BIN 1 READ_ERR", replacement])
            .Concat(Declarations("timer", ["// RF_WF_BIN 1 READ_ERR"]));
        var error = Assert.Throws<InvalidDataException>(() => Compare(expected, actual));
        Assert.Contains(diagnostic, error.Message);
    }

    [Fact]
    public void DuplicateBaselineIdCannotMaskAnOmission()
    {
        var error = Assert.Throws<InvalidDataException>(() => ReadBaseline(
            [Header, "gpio,1,READ_ERR,hit,,", "gpio,1,WRITE_ERR,unhit,,"], out _));
        Assert.Contains("Duplicate", error.Message);
    }

    // The reviewed table uses six comma-free columns. Baseline outcomes describe
    // the original run and must never be inferred from current testbench text.
    private static Goal[] ReadBaseline(string[] rows, out int unhit)
    {
        if (rows.Length == 0 || rows[0] != Header) throw new InvalidDataException("Unexpected bin inventory header.");
        var goals = new List<Goal>();
        var seen = new HashSet<(string, uint)>();
        unhit = 0;
        foreach (string row in rows.Skip(1))
        {
            string[] columns = row.Split(',');
            if (columns.Length != 6 || columns[3] is not ("hit" or "unhit"))
                throw new InvalidDataException($"Invalid bin inventory row: {row}");
            var goal = Parse(columns[0], columns[1], columns[2]);
            if (!seen.Add((goal.Block, goal.Id))) throw new InvalidDataException($"Duplicate baseline goal {goal}");
            goals.Add(goal);
            if (columns[3] == "unhit") unhit++;
        }
        return goals.ToArray();
    }

    private static IEnumerable<Goal> Declarations(string block, IEnumerable<string> lines)
    {
        const string marker = "// RF_WF_BIN";
        foreach (string line in lines)
        {
            string text = line.Trim();
            if (!text.StartsWith(marker, StringComparison.Ordinal)) continue;
            string[] parts = text.Split(' ', 4, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 4 || parts[1] != "RF_WF_BIN")
                throw new InvalidDataException($"Malformed bin in {block}: {line}");
            yield return Parse(block, parts[2], parts[3]);
        }
    }

    private static Goal Parse(string block, string number, string label)
    {
        if (string.IsNullOrWhiteSpace(block) || string.IsNullOrWhiteSpace(label) ||
            !uint.TryParse(number, NumberStyles.None, CultureInfo.InvariantCulture, out uint id))
            throw new InvalidDataException($"Invalid goal {block}/{number}/{label}");
        return new(block, id, label);
    }

    private static void Compare(IEnumerable<Goal> expected, IEnumerable<Goal> actual)
    {
        var remaining = expected.ToDictionary(g => (g.Block, g.Id));
        var seen = new HashSet<(string, uint)>();
        foreach (var goal in actual)
        {
            var key = (goal.Block, goal.Id);
            if (!seen.Add(key)) throw new InvalidDataException($"Duplicate declared goal {goal}");
            if (!remaining.Remove(key, out var reviewed)) throw new InvalidDataException($"Unexpected goal {goal}");
            if (reviewed.Label != goal.Label) throw new InvalidDataException($"Renamed {reviewed} to {goal.Label}");
        }
        if (remaining.Count != 0) throw new InvalidDataException($"Missing {remaining.Values.First()}");
    }
}
