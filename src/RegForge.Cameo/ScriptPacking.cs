using Cameo.Runtime.Interop;
using RegForge.Core.Model;
using RegForge.Core.Packing;

namespace RegForge.Cameo;

public sealed partial class RegForgeScriptBuilder
{
    private NativePack? _pack;

    private void PackError(string message) =>
        _diags.Add(new(DiagnosticSeverity.Error, "RF_PACK", message));

    /// <summary>Begin a region at a byte offset, or -1 for the current cursor.</summary>
    [Expose("pack")]
    public void BeginPack(string name, long offset = -1)
    {
        if (_pack != null || _activeGroup != null || _activeMailboxName != null ||
            _activeEnum != null || _activeReg != null || offset < -1)
        {
            PackError("rf.pack requires block scope and a valid offset.");
            return;
        }
        _pack = new(name, offset == -1 ? _autoOffset : (ulong)offset);
    }

    /// <summary>Reserve a physical inclusive range in each packed word.</summary>
    [Expose("reserved")]
    public void ReservePacked(int high, int low)
    {
        if (_pack == null || low < 0 || high < low || high >= Block.DataWidth)
            PackError("Invalid packed reservation or no open pack.");
        else _pack.Reserve(high, low);
    }

    /// <summary>Reserve a physical inclusive bit range only at this region-relative word.</summary>
    [Expose("reserved_word")]
    public void ReservePackedWord(int word, int high, int low)
    {
        if (_pack == null || word < 0 || low < 0 || high < low || high >= Block.DataWidth)
            PackError("Invalid word-specific reservation or no open pack.");
        else _pack.ReserveWord(word, high, low);
    }

    /// <summary>Declare group rules before adding members. Set together false for a soft preference.</summary>
    [Expose("pack_group")]
    public void PackGroup(string name, bool together, bool contiguous, bool exclusive, bool preferTogether, bool ordered)
    {
        if (_pack == null || !_pack.DefineGroup(name, new(together, contiguous, exclusive, preferTogether, ordered)))
            PackError($"Declare group {name} once inside a pack before its members.");
    }

    /// <summary>Add a field. -1 leaves a physical bit or relative word free. Groups default to co-location.</summary>
    [Expose("pack_field")]
    public void PackField(string name, int width, string access = "rw", long reset = 0, int alignment = 1,
        int bit = -1, int word = -1, string group = "", string clock = "", bool shadow = false)
    {
        if (_pack == null || width < 1 || width > Block.DataWidth || bit < -1 || word < -1 ||
            access is not ("ro" or "rw" or "wo" or "w1c" or "w1p"))
        {
            PackError($"Invalid packed field {name} or no open pack.");
            return;
        }
        var field = new FieldDef { Name = name, Msb = width - 1, Lsb = 0,
            Access = Enum.Parse<FieldAccess>(access, true), ResetValue = unchecked((ulong)reset),
            HwAccess = access switch { "ro" => HwAccess.Write, "w1c" => HwAccess.Set, _ => HwAccess.Read } };
        _pack.Add(field, alignment, bit == -1 ? null : bit, word == -1 ? null : word,
            group == "" ? null : group, clock == "" ? null : clock, shadow);
    }

    /// <summary>Optimize or replay this region and advance the address cursor.</summary>
    [Expose("end_pack")]
    public void EndPack()
    {
        if (_pack == null) PackError("No open pack.");
        else _pack.Complete(Block, _diags, ref _autoOffset);
        _pack = null;
    }
}
