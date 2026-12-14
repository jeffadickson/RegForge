using RegForge.Cameo;
using RegForge.Core.Analysis;
using RegForge.Core.Model;
using Xunit;

namespace RegForge.Tests;

/// <summary>G14–G16. Test the physical map, independent spaces and named visibility using a hand-written address oracle.</summary>
public sealed class SocViewTests
{
    private static string Example(string file) => Path.GetFullPath(Path.Combine(AppContext.BaseDirectory,
        "../../../../../examples/hierarchy", file));

    private static readonly SocLayout Board = new("BOARD", [
        new("WEST.ADC0", "leaf", 0x40000000, 1024, 1024, 0, 0, "", 0),
        new("EAST", "system", 0x40002000, 4096, 4096, 0, 8192, "", 0),
        new("EAST.ADC1", "leaf", 0x40002800, 1024, 1024, 0, 2048, "", 0),
        new("DEBUG", "reserved", 0x40001000, 4096, 4096, 0, 4096, "", 0)
    ]);

    private static readonly List<SocComposedInstance> Leaves =
    [
        new(new("WEST__ADC0", "west", 0x40000000, 1024), new RegisterBlock(), 1024),
        new(new("EAST__ADC1", "east", 0x40002800, 1024), new RegisterBlock(), 1024)
    ];

    [Theory]
    [InlineData("rfg")]
    [InlineData("cameo")]
    [InlineData("json")]
    public void LogicalAddressDependsOnMasterAndVisibility(string extension)
    {
        var view = SocViewProject.Read(Example($"board.views.{extension}"));
        var routes = view.Resolve(Board, Leaves);
        Assert.Equal(4, routes.Count);
        ulong? Translate(uint master, ulong address)
        {
            foreach (var route in routes)
                if (route.Id == master && route.TryTranslate(address, out ulong physical)) return physical;
            return null;
        }
        Assert.Equal(0x40000000UL, Translate(1, 0x1000));
        Assert.Equal(0x400003FFUL, Translate(2, 0x13FF));
        Assert.Equal(0x40002804UL, Translate(3, 0x1000));
        Assert.Equal(0x40002807UL, Translate(3, 0x1003));
        Assert.Equal(0x40002800UL, Translate(1, 0x2000));
        Assert.Equal(0x40002BFFUL, Translate(1, 0x23FF));
        Assert.Null(Translate(3, 0x1004));
        Assert.Null(Translate(2, 0x2000));
        Assert.Null(Translate(4, 0x1000));
        Assert.Null(Translate(1, 0x0FFF));
        Assert.Null(Translate(1, 0x2400));
    }

    [Theory]
    [InlineData("collision")]
    [InlineData("wrap")]
    [InlineData("misaligned")]
    [InlineData("partial")]
    [InlineData("too-large")]
    [InlineData("reserved")]
    [InlineData("gap")]
    [InlineData("missing")]
    [InlineData("duplicate-id")]
    [InlineData("undefined-allow")]
    [InlineData("duplicate-allow")]
    [InlineData("no-allow")]
    [InlineData("bad-space")]
    public void RejectInvalidViewsBeforeGeneratingRoutes(string fault)
    {
        var view = SocViewProject.Read(Example("board.views.rfg"));
        var aliases = view.Spaces[0].Aliases;
        var a = aliases[1];
        aliases[1] = fault switch
        {
            "collision" => a with { Address = 0x13FC },
            "wrap" => a with { Address = ulong.MaxValue - 3 },
            "misaligned" => a with { Address = 0x2001 },
            "partial" => a with { Size = 3 },
            "too-large" => a with { Size = 2049 },
            "reserved" => a with { Target = "DEBUG" },
            "gap" => a with { Offset = 0 },
            "missing" => a with { Target = "MISSING" },
            _ => a
        };
        var master = view.Masters[1];
        view.Masters[1] = fault switch
        {
            "duplicate-id" => master with { Id = 1 },
            "undefined-allow" => master with { Allow = ["RESULT"] },
            "duplicate-allow" => master with { Allow = ["CONTROL", "control"] },
            "no-allow" => master with { Allow = [] },
            "bad-space" => master with { Space = "MISSING" },
            _ => master
        };
        Assert.Throws<InvalidDataException>(() => view.Resolve(Board, Leaves));
    }

    [Fact]
    public void TopByteIsRepresentableWithoutWrappingTheAperture()
    {
        var view = SocViewProject.Read(Example("board.views.rfg"));
        var aliases = view.Spaces[1].Aliases;
        aliases[0] = aliases[0] with { Address = ulong.MaxValue - 3 };
        var route = view.Resolve(Board, Leaves).Single(r => r.Id == 3);
        Assert.True(route.TryTranslate(ulong.MaxValue, out ulong translated));
        Assert.Equal(0x40002807UL, translated);
        Assert.False(route.TryTranslate(0, out _));
    }

    [Fact]
    public void SystemAuditExercisesViewRtlAndLocksMasterBindings()
    {
        string source = Example("system.soc.rfg"), views = Example("board.views.rfg");
        var result = SocViewProject.Build(source, views, 2);
        Assert.False(result.HasErrors, string.Join(" ", result.Diagnostics));
        Assert.Contains(result.Audit!.Checks, c => c.Passed && c.Evidence.Contains("3 masters"));
        Assert.Contains(result.Files, f => f.Category == "view-header" && f.Content.Contains("BOARD_VIEW_M3_STREAM_RESULT_BASE UINT64_C(0x1000)"));
        Assert.Contains(result.Files, f => f.Category == "view-json" && f.Content.Contains("EAST.ADC1"));
        Assert.Contains(result.Files, f => f.Category == "view-rtl" && f.Content.Contains("rf_board_views"));
        Assert.Contains(result.Files, f => f.RelativePath.EndsWith(".html") && f.Content.Contains("Master address views"));
        string frozen = result.Layout!.Serialize();
        Assert.Contains("SERVICE", frozen);
        Assert.Throws<InvalidDataException>(() => SocViewProject.Build(source, views, 1, frozen.Replace("SERVICE", "CHANGED")));
    }
}
