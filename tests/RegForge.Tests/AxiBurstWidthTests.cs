using RegForge.Core.Model;
using RegForge.Core.Validation;
using Xunit;

namespace RegForge.Tests;

/// <summary>AXI byte lanes must be representable by the AxSIZE encoding.</summary>
public sealed class AxiBurstWidthTests
{
    [Theory]
    [InlineData(4, true)]
    [InlineData(8, false)]
    [InlineData(16, false)]
    [InlineData(24, true)]
    [InlineData(32, false)]
    [InlineData(48, true)]
    [InlineData(64, false)]
    public void WidthConstraintAppliesOnlyToFullAxi(int width, bool rejected)
    {
        static bool Rejects(int width, BusProtocol protocol)
        {
            var model = new RegisterBlock { Name = "width_probe", DataWidth = width, AutoHealth = false };
            model.Buses.Clear();
            model.Buses.Add(protocol);
            return DesignRuleChecker.ElaborateAndValidate(model).Any(d =>
                d.Code == "DRC003" && d.Severity == DiagnosticSeverity.Error);
        }

        Assert.Equal(rejected, Rejects(width, BusProtocol.Axi4Full));
        Assert.False(Rejects(width, BusProtocol.Direct));
    }
}
