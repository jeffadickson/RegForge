using RegForge.Core.Importers;
using RegForge.Core.Model;
using RegForge.Core.Translators;
using Xunit;

namespace RegForge.Tests;

/// <summary>Regressions for hierarchy omission and lossy software access translation (G01/G02).</summary>
public sealed class TranslationAccessTests
{
    private static string Example(string file) => File.ReadAllText(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "..", "examples", "rdl_gaps", file));

    [Fact]
    public void RepeatedInstancesRetainIndependentRegistersAndAbsoluteOffsets()
    {
        var (map, errors) = SpecImporters.ParseSystemRdl(Example("two_devices.rdl"));
        Assert.Empty(errors);
        Assert.Equal("board", map.Name);
        Assert.Equal(new[] { "west_control", "east_control" }, map.Registers.Select(r => r.Name));
        Assert.Equal(new ulong[] { 0x100, 0x200 }, map.Registers.Select(r => r.Offset));
        Assert.NotSame(map.Registers[0].Fields[0], map.Registers[1].Fields[0]);
        Assert.All(map.Registers, r => Assert.Equal(FieldAccess.W1s, r.Fields[1].Access));
    }

    [Fact]
    public void NestedOffsetsAreAppliedOnceAndDescriptionsCannotDeclareHardware()
    {
        const string source = """
            addrmap p { reg { field { desc = "https://example.org/{onwrite=woset;}"; sw=rw; } f[0:0]; } reg_a @ 4; };
            addrmap pair { p a @ 0; p b @ 16; };
            addrmap system { pair left @ 32; pair right @ 64; };
            """;
        var (map, errors) = SpecImporters.ParseSystemRdl(source);
        Assert.Empty(errors);
        Assert.Equal(new ulong[] { 36, 52, 68, 84 }, map.Registers.Select(r => r.Offset));
        Assert.All(map.Registers, r => Assert.Equal(FieldAccess.Rw, Assert.Single(r.Fields).Access));
    }

    [Theory]
    [InlineData("addrmap board { missing child @ 0; };")]
    [InlineData("addrmap board { board child @ 0; };")]
    [InlineData("addrmap board { reg { field { sw=rw; } f[0:0]; } ctrl;")]
    [InlineData("addrmap board { reg { field { sw=rw; onwrite=wzt; } f[0:0]; } ctrl; };")]
    [InlineData("addrmap board { reg { field { sw=w; onread=rclr; } f[0:0]; } ctrl; };")]
    [InlineData("addrmap board { reg { field { sw=rw; sw=r; } f[0:0]; } ctrl; };")]
    [InlineData("addrmap board { reg { field { sw=rw; } f[0:0]; } ctrl; p x[4] @ 0; };")]
    public void IncompleteMapOrUnsupportedPropertiesFailWithoutPartialRegisters(string input)
    {
        var (map, errors) = SpecImporters.ParseSystemRdl(input);
        Assert.Empty(map.Registers);
        Assert.Contains(errors, d => d.Severity == DiagnosticSeverity.Error);
    }

    [Fact]
    public void SideEffectsSurviveCameoToSystemRdlAndBack()
    {
        var (map, errors) = UtilityTranslators.Import("cameo", Example("side_effects.rfg"));
        Assert.Empty(errors);
        string text = UtilityTranslators.Export("peakrdl", map);
        Assert.Contains("onwrite = woset;", text);
        Assert.Contains("onwrite = woclr;", text);
        Assert.Contains("onwrite = wot;", text);
        Assert.Contains("onread = rclr;", text);
        var (result, importErrors) = SpecImporters.ParseSystemRdl(text);
        Assert.Empty(importErrors);
        Assert.Equal(new[] { FieldAccess.W1c, FieldAccess.W1s, FieldAccess.W1t, FieldAccess.Rc },
            Assert.Single(result.Registers).Fields.Select(f => f.Access));
    }

    [Theory]
    [InlineData("cameo")]
    [InlineData("peakrdl")]
    [InlineData("opentitan")]
    [InlineData("hdl-registers")]
    public void EverySoftwareModeRoundTripsOrReportsSpecificAccessLoss(string target)
    {
        foreach (var access in Enum.GetValues<FieldAccess>())
        {
            var map = new RegisterBlock { Name = "unit", AutoHealth = false };
            var reg = new RegisterDef { Name = "CTRL", Width = 32 };
            var hw = access switch { FieldAccess.Ro => HwAccess.Write, FieldAccess.RoConst => HwAccess.None, _ => HwAccess.Read };
            reg.Fields.Add(new FieldDef { Name = "FLAG", Access = access, HwAccess = hw });
            map.Registers.Add(reg);
            bool supported = target switch
            {
                "opentitan" => access is FieldAccess.Rw or FieldAccess.Wo or FieldAccess.Ro or FieldAccess.W1s
                    or FieldAccess.W1c or FieldAccess.W0c or FieldAccess.Rc,
                "hdl-registers" => access is FieldAccess.Rw or FieldAccess.Wo or FieldAccess.Ro or FieldAccess.W1p,
                _ => true
            };
            if (!supported)
            {
                var error = Assert.Throws<InvalidDataException>(() => UtilityTranslators.Export(target, map));
                Assert.Contains("RF212", error.Message);
                Assert.Contains("CTRL.FLAG", error.Message);
                continue;
            }
            var (result, errors) = UtilityTranslators.Import(target, UtilityTranslators.Export(target, map), "unit");
            Assert.Empty(errors);
            var field = Assert.Single(Assert.Single(result.Registers).Fields);
            Assert.Equal(access, field.Access);
            Assert.Equal(hw, field.HwAccess);
        }
    }

    [Theory]
    [InlineData("opentitan", "{ name: \"demo\", registers: [{ name: \"CTRL\", fields: [{name: \"RUN\", bits: \"0\", swaccess: \"r0w1c\"}] }] }")]
    [InlineData("hdl-registers", "[ctrl]\nmode = \"r_wpulse\"")]
    [InlineData("yaml", "name: X\nregisters:\n  - name: CTRL\n    fields:\n      - name: RUN\n        access: unknown")]
    [InlineData("json", "{\"name\":\"X\",\"registers\":[{\"name\":\"CTRL\",\"fields\":[{\"name\":\"RUN\",\"access\":\"unknown\"}]}]}")]
    public void UnknownAccessDoesNotBecomeReadWrite(string format, string input)
    {
        var (_, errors) = UtilityTranslators.Import(format, input);
        Assert.Contains(errors, d => d.Severity == DiagnosticSeverity.Error);
    }
}
