using RegForge.Hse;

namespace RegForge.Examples;

/// <summary>Offline counterpart to the Python mission console. All writes stay in the simulator.</summary>
public static class MissionConsole
{
    /// <summary>Exercise the generated StarTracker map and return communication statistics.</summary>
    public static (int Retries, long Frames) Run(RegMapManifest map)
    {
        var faults = new FaultInjectTransport(new InMemorySimTransport(map), 2);
        var retry = new RetryTransport(faults, 4);
        var metrics = new MetricsTransport(retry);
        using var device = new RegForgeClient(map, metrics);
        if (!device.Ping().SchemaMatchesManifest) throw new InvalidDataException("Wrong map.");

        device.WriteField("POWER_SWITCHES", "CAM_PWR", 1);
        device.WriteField("POWER_SWITCHES", "RW_PWR", 7);
        device.WriteRegister("ADCS_MODE_CTRL", 0x27, autoUnlock: true);
        device.SendMailboxGroup("SLEW_TARGET", new Dictionary<string, ulong>
        {
            ["TARGET_RA"] = 101287155, ["TARGET_DEC"] = 16716116, ["TARGET_COMMIT"] = (7 << 16) | 1200
        });
        if (device.ReadField("POWER_SWITCHES", "CAM_PWR") != 1 ||
            device.ReadField("POWER_SWITCHES", "RW_PWR") != 7 ||
            device.ReadField("ADCS_MODE_CTRL", "MODE") != 3 ||
            device.ReadRegister("TARGET_RA") != 101287155)
            throw new InvalidDataException("Readback mismatch.");

        var snapshot = device.DumpAll();
        device.TriggerEccScrub();
        if (!device.ReadHealth().IsHealthy || device.DiffAgainstSnapshot(snapshot).Count != 0)
            throw new InvalidDataException("Unexpected state after scrub.");
        return (retry.RetryCount, metrics.FrameCount);
    }
}
