using System.Text.Json;
using global::Cameo;
using global::Cameo.Runtime;
using global::Cameo.Runtime.Interop;
using RegForge.Core.Analysis;
using RegForge.Core.Generators.Software;
using RegForge.Core.Model;
using RegForge.Core.Validation;
using Xunit;

namespace RegForge.Tests;

/// <summary>Regression cases for the register map, calibration and on-target script contracts.</summary>
public sealed class ReviewRegressionTests
{
    private static RegisterBlock Sample(params (ulong Raw, double Phys)[] points)
    {
        var field = new FieldDef { Name = "BIAS", Lsb = 0, Msb = 11, Units = "V" };
        field.CalibrationLut.AddRange(points);
        var reg = new RegisterDef { Name = "CTRL", Fields = { field,
            new FieldDef { Name = "OTHER", Lsb = 16, Msb = 31 } } };
        return new RegisterBlock { Name = "sample", HealthBaseOffset = 0x100, Registers = { reg } };
    }

    private static RegisterBlock Valid(RegisterBlock block)
    {
        var diagnostics = DesignRuleChecker.ElaborateAndValidate(block);
        Assert.DoesNotContain(diagnostics, d => d.Severity == DiagnosticSeverity.Error);
        Assert.Equal(block.SchemaHash, DesignRuleChecker.ComputeSchemaHash(block));
        return block;
    }

    [Fact]
    public void CurveChangesAffectDiffAndIdentityButOrderingDoesNot()
    {
        var a = Valid(Sample((0, -40), (2048, 25), (4095, 125)));
        var b = Valid(Sample((0, -40), (2048, 50), (4095, 125)));
        var c = Valid(Sample((4095, 125), (2048, 25), (0, -40)));
        Assert.True(SpecDiffAnalyzer.Compare(a, b).HasBreakingChanges);
        Assert.NotEqual(a.SchemaHash, b.SchemaHash);
        Assert.Empty(SpecDiffAnalyzer.Compare(a, c).Changes);
        Assert.Equal(a.SchemaHash, c.SchemaHash);
        Assert.Equal((ulong)b.SchemaHash, b.Registers.Single(r => r.Name == "RF_SCHEMA_HASH").ResetValue);
    }

    [Fact]
    public void OffsetChangesAreVisibleInBothReportAndHash()
    {
        static RegisterBlock Linear(double offset)
        {
            var b = Sample();
            b.Registers[0].Fields[0].Scale = 0.5;
            b.Registers[0].Fields[0].PhysOffset = offset;
            return Valid(b);
        }
        var a = Linear(2);
        var b = Linear(3);
        var md = SpecDiffAnalyzer.FormatMarkdown(SpecDiffAnalyzer.Compare(a, b));
        Assert.Contains("offset=2", md);
        Assert.Contains("offset=3", md);
        Assert.NotEqual(a.SchemaHash, b.SchemaHash);
    }

    [Theory]
    [InlineData(1, 0, 2)]
    [InlineData(1, 2, 1)]
    [InlineData(1, -1, 1)]
    [InlineData(1, double.NaN, 2)]
    [InlineData(1, double.PositiveInfinity, 2)]
    [InlineData(4096, 3, 2)]
    [InlineData(0, 1, 2)]
    public void InvalidCurvesFailValidation(int raw, double middle, double last)
    {
        var b = Sample((0, 0), ((ulong)raw, middle), (4095, last));
        Assert.Contains(DesignRuleChecker.ElaborateAndValidate(b), d => d.Code == "DRC068");
    }

    [Fact]
    public void SinglePointIsInvalid()
    {
        Assert.Contains(DesignRuleChecker.ElaborateAndValidate(Sample((0, 1))), d => d.Code == "DRC068");
    }

    [Fact]
    public void IncreasingAndDecreasingCurvesRequireStrictOrdering()
    {
        // Fixed seed exercises both orientations, shuffled input and a plateau at either end.
        var random = new Random(121226);
        for (int i = 0; i < 64; ++i)
        {
            int sign = i % 2 == 0 ? 1 : -1;
            int y = sign * random.Next(1, 1000);
            ulong x = (ulong)random.Next(1, 4095);
            Valid(Sample((x, y), (0, 0), (4095, 1000 * sign)));
            var bad = Sample((0, 0), (x, i % 4 < 2 ? 0 : 1000 * sign), (4095, 1000 * sign));
            Assert.Contains(DesignRuleChecker.ElaborateAndValidate(bad), d => d.Code == "DRC068");
        }
    }

    [Theory]
    [InlineData("0:1,bad,2:3")]
    [InlineData("0:1,,2:3")]
    [InlineData("0:1,4:,2:3")]
    [InlineData("0:1,-1:0,2:3")]
    [InlineData("")]
    public void InvalidCsvPointIsNotDiscarded(string curve)
    {
        var script = $$"""
            rf.reg("CTRL", 0, 32, "none", "none", 0, "byte_strobe", "", "", "none", 2, "standard", false, "", false, false, false, "")
            rf.field_lut("BIAS", 11, 0, "rw", 0, "{{curve}}", "V", "", "")
            rf.end_reg()
            """;
        var result = RegForge.Cameo.CameoRegScriptHost.Evaluate(script);
        Assert.Contains(result.Diagnostics, d => d.Code == "DRC068");
    }

    [Fact]
    public void SchemaUsesCultureIndependentNumbersAndDistinguishesUnits()
    {
        var original = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            var a = Valid(Sample((0, -1.25), (2, 3.5)));
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("fr-FR");
            Assert.Equal(a.SchemaHash, DesignRuleChecker.ComputeSchemaHash(a));
            var b = Sample((0, -1.25), (2, 3.5));
            b.Registers[0].Fields[0].Units = "mV";
            Assert.NotEqual(a.SchemaHash, Valid(b).SchemaHash);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = original; }
    }

    [Fact]
    public void WindowBoundaryFuzzMatchesWideArithmetic()
    {
        // Independent 128-bit oracle checks partial last words and address-space wrap.
        var random = new Random(71212);
        var b = Sample();
        for (int i = 0; i < 48; ++i)
        {
            ulong offset = (ulong)random.Next(32) * 4;
            b.Registers[0].Offset = offset;
            ulong start = ulong.MaxValue - (ulong)random.Next(160);
            ulong size = offset + (ulong)random.Next(8);
            bool valid = size >= offset + 4 && (UInt128)start + size <= (UInt128)ulong.MaxValue + 1;
            var result = Compose(b, start, size);
            Assert.Equal(valid, !result.HasErrors);
            Assert.Equal(valid, result.Files.Count != 0);
        }
    }

    private static SocComposeResult Compose(RegisterBlock block, ulong start, ulong? size, ulong? second = null)
    {
        string path = Path.GetTempFileName();
        try
        {
            object Window(string name, ulong address) => new { instance = name, spec = path, base_address = address, size_bytes = size };
            var peripherals = new List<object> { Window("A", start) };
            if (second.HasValue) peripherals.Add(Window("B", second.Value));
            File.WriteAllText(path, JsonSerializer.Serialize(new { peripherals }, new JsonSerializerOptions
            {
                DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
            }));
            return SocComposer.ComposeFromJson(path, _ => (block, []));
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void WindowsMustContainWholeWordsAndMemoryAndCannotWrap()
    {
        var block = Sample();
        block.Registers.Add(new RegisterDef { Name = "DIR", Offset = 4 });
        var collision = Compose(block, 0, 4, 4);
        Assert.True(collision.HasErrors);
        Assert.Empty(collision.Files);
        Assert.False(Compose(block, 0, 8, 8).HasErrors);
        Assert.True(Compose(block, 0, 0).HasErrors);
        Assert.True(Compose(block, ulong.MaxValue - 6, 8).HasErrors);
        Assert.False(Compose(block, ulong.MaxValue - 7, 8).HasErrors);
        block.Registers[1].Kind = RegisterKind.MemWindow;
        block.Registers[1].MemDepth = 3;
        Assert.True(Compose(block, 0, 15).HasErrors);
        Assert.False(Compose(block, 0, 16).HasErrors);
        block.AddrWidth = 32;
        Assert.Equal(1UL << 32, Assert.Single(Compose(block, 0, null).Instances).SizeBytes);
    }

    /// <summary>Simulated MMIO with optional identity and readback failures.</summary>
    public sealed class Bus(RegisterBlock block, int failure)
    {
        internal readonly List<long> Writes = [];
        internal const long Original = 0xABCD0123;
        private long word = Original;

        /// <summary>Read the elaborated constants or the simulated state.</summary>
        [Expose("read32")]
        public long Read(long address)
        {
            long offset = address - 0x40000000;
            if (offset == 0) return failure == 3 && Writes.Count == 1 ? word ^ 1 : word;
            var r = block.Registers.Single(r => (long)r.Offset == offset);
            if ((failure == 1 && r.Name == "RF_MAGIC_ID") || (failure == 2 && r.Name == "RF_SCHEMA_HASH")) return 0;
            return (long)r.ResetValue;
        }

        /// <summary>Record the complete bus word, including neighboring fields.</summary>
        [Expose("write32")]
        public void Write(long address, long value)
        {
            Assert.Equal(0x40000000L, address);
            Writes.Add(value);
            word = value;
        }
    }

    [Theory]
    [InlineData(0)]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(3)]
    public void ExecuteBringupAgainstSimulatedBus(int failure)
    {
        var b = Valid(Sample((0, 0), (2048, 25), (4095, 125)));
        var bus = new Bus(b, failure);
        using var engine = CameoEngine.CreateHermetic(maxSteps: 10000, typeCheck: true);
        engine.Expose("axi", bus);
        var result = engine.TryRunString(CameoEmbedGenerator.GenerateBringupScript(b), "bringup.cameo");
        if (result.Value is CompileFailed cf) Assert.Fail(string.Join("\n", cf.Diagnostics));
        var done = Assert.IsType<RunCompleted>(result.Value);
        Assert.Equal(failure == 0 ? "0" : "1", Assert.Single(done.Values).ToString());
        if (failure is 1 or 2) Assert.Empty(bus.Writes);
        else Assert.Equal(new long[] { 0xABCD0800, Bus.Original }, bus.Writes);
    }

    [Fact]
    public void NoWriteWithoutIdentityOrWithSideEffects()
    {
        var b = Sample((0, 1), (1, 2));
        b.AutoHealth = false;
        Assert.DoesNotContain("axi.write32", CameoEmbedGenerator.GenerateBringupScript(Valid(b)));
        b = Sample((0, 1), (1, 2));
        b.Registers[0].Fields[1].Access = FieldAccess.Rc;
        Assert.DoesNotContain("axi.write32", CameoEmbedGenerator.GenerateBringupScript(Valid(b)));
    }
}
