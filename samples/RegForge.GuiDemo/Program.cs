using System.Globalization;
using RegForge.Hse;

namespace RegForge.GuiDemo;

internal static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        string? initialManifest = args.Length > 0 && File.Exists(args[0]) ? args[0] : null;
        if (initialManifest?.EndsWith(".hse.json", StringComparison.OrdinalIgnoreCase) == true)
            Application.Run(new SystemExplorerForm(initialManifest));
        else
            Application.Run(new HseInspectorForm(initialManifest));
    }
}

/// <summary>
/// Interactive C# Ground Support Equipment (HSE/GSE) Register Inspector &amp; Bitfield Workbench.
/// Dynamically loads any RegForge .regmap.json manifest and communicates over RFGP v1 (Sim or TCP/UART).
/// </summary>
public sealed class HseInspectorForm : Form
{
    private RegForgeClient? _client;
    private InMemorySimTransport? _simTransport;

    private readonly TextBox _manifestPathBox = new() { Width = 360, ReadOnly = true };
    private readonly TextBox _tcpEndpointBox = new() { Width = 140, Text = "127.0.0.1:4001" };
    private readonly RadioButton _simRadio = new() { Text = "Offline Sim", Checked = true, AutoSize = true };
    private readonly RadioButton _tcpRadio = new() { Text = "TCP/UART Bridge", AutoSize = true };
    private readonly Label _pingStatusLbl = new() { Text = "Disconnected", AutoSize = true, Font = new Font("Segoe UI", 9.5f, FontStyle.Bold) };
    private readonly Label _healthStatusLbl = new() { Text = "Health: —", AutoSize = true };

    private readonly DataGridView _regGrid = new()
    {
        Dock = DockStyle.Fill,
        ReadOnly = true,
        SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        MultiSelect = false,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false,
        RowHeadersVisible = false
    };

    private readonly DataGridView _fieldGrid = new()
    {
        Dock = DockStyle.Fill,
        AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
        AllowUserToAddRows = false,
        RowHeadersVisible = false
    };

    private readonly TextBox _rawHexBox = new() { Width = 130, Font = new Font("Consolas", 10f) };
    private readonly TextBox _writeMaskBox = new() { Width = 130, Text = "0xFFFFFFFF", Font = new Font("Consolas", 10f) };
    private readonly CheckBox _autoUnlockChk = new() { Text = "Auto-Unlock", Checked = true, AutoSize = true };
    private readonly TextBox _packetLog = new()
    {
        Dock = DockStyle.Fill,
        Multiline = true,
        ReadOnly = true,
        ScrollBars = ScrollBars.Vertical,
        Font = new Font("Consolas", 9f),
        BackColor = Color.FromArgb(15, 23, 42),
        ForeColor = Color.FromArgb(125, 211, 252)
    };

    private RegisterManifest? _selectedReg;

    public HseInspectorForm(string? initialManifestPath)
    {
        Text = "RegForge HSE — Ground Support Register Inspector & Bitfield Workbench";
        Width = 1240;
        Height = 780;
        StartPosition = FormStartPosition.CenterScreen;

        BuildLayout();

        if (initialManifestPath is not null)
            LoadManifest(initialManifestPath);
    }

    private void BuildLayout()
    {
        // Top Connection Toolbar
        var topPanel = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 74, Padding = new Padding(8), WrapContents = true };
        var loadBtn = new Button { Text = "Load .regmap.json...", AutoSize = true };
        loadBtn.Click += (_, _) => BrowseManifest();

        var systemBtn = new Button { Text = "Open system…", AutoSize = true };
        systemBtn.Click += (_, _) =>
        {
            using var file = new OpenFileDialog { Filter = "System index (*.hse.json)|*.hse.json" };
            if (file.ShowDialog(this) == DialogResult.OK) new SystemExplorerForm(file.FileName).Show(this);
        };

        var connectBtn = new Button { Text = "Connect & PING", AutoSize = true };
        connectBtn.Click += (_, _) => ConnectAndPing();

        var refreshBtn = new Button { Text = "Refresh All", AutoSize = true };
        refreshBtn.Click += (_, _) => RefreshAllRegisters();

        var injectSeuBtn = new Button { Text = "Sim SEU (SBE)", AutoSize = true };
        injectSeuBtn.Click += (_, _) => SimulateSeu("sbe");

        var injectTmrBtn = new Button { Text = "Sim SEU (TMR)", AutoSize = true };
        injectTmrBtn.Click += (_, _) => SimulateSeu("tmr");

        var scrubBtn = new Button { Text = "Scrub ECC", AutoSize = true };
        scrubBtn.Click += (_, _) => TriggerScrub();

        var snapBtn = new Button { Text = "Export Snapshot", AutoSize = true };
        snapBtn.Click += (_, _) => ExportSnapshot();

        topPanel.Controls.AddRange(
        [
            new Label { Text = "Manifest:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) },
            _manifestPathBox, loadBtn, systemBtn, _simRadio, _tcpRadio, _tcpEndpointBox,
            connectBtn, refreshBtn, injectSeuBtn, injectTmrBtn, scrubBtn, snapBtn,
            _pingStatusLbl, _healthStatusLbl
        ]);

        // Main Split: Left Register Map | Right Bitfield Editor + Packet Monitor
        var mainSplit = new SplitContainer { Dock = DockStyle.Fill, Size = new Size(1200, 640), SplitterDistance = 540 };
        var rightSplit = new SplitContainer { Dock = DockStyle.Fill, Size = new Size(640, 640), Orientation = Orientation.Horizontal, SplitterDistance = 420 };

        _regGrid.Columns.Add("Offset", "Offset");
        _regGrid.Columns.Add("Name", "Register");
        _regGrid.Columns.Add("Value", "Live Hex");
        _regGrid.Columns.Add("Hardening", "Hardening");
        _regGrid.Columns.Add("Lock", "Lock");
        _regGrid.Columns.Add("Domain", "Clock / CDC");
        _regGrid.SelectionChanged += (_, _) => OnRegisterSelected();

        _fieldGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Bits", HeaderText = "Bits", ReadOnly = true });
        _fieldGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Name", HeaderText = "Field", ReadOnly = true });
        _fieldGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Access", HeaderText = "Access", ReadOnly = true });
        _fieldGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Value", HeaderText = "Hex Value (Editable)" });
        _fieldGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Decoded", HeaderText = "Enum / Units", ReadOnly = true });
        _fieldGrid.Columns.Add(new DataGridViewTextBoxColumn { Name = "Desc", HeaderText = "Description", ReadOnly = true });

        // Field action toolbar
        var regActionBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6) };
        var writeRawBtn = new Button { Text = "Write Full", AutoSize = true };
        writeRawBtn.Click += (_, _) => WriteSelectedFull();
        var writeMaskBtn = new Button { Text = "Write Masked", AutoSize = true };
        writeMaskBtn.Click += (_, _) => WriteSelectedMasked();
        var applyFieldsBtn = new Button { Text = "Apply Field Edits", AutoSize = true };
        applyFieldsBtn.Click += (_, _) => ApplyFieldGridEdits();
        var unlockBtn = new Button { Text = "Run Lock Seq", AutoSize = true };
        unlockBtn.Click += (_, _) => RunSelectedLockSequence();

        regActionBar.Controls.AddRange(
        [
            new Label { Text = "Value:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, _rawHexBox,
            new Label { Text = "Mask:", AutoSize = true, Padding = new Padding(0, 6, 0, 0) }, _writeMaskBox,
            _autoUnlockChk, writeRawBtn, writeMaskBtn, applyFieldsBtn, unlockBtn
        ]);

        var rightTop = new Panel { Dock = DockStyle.Fill };
        rightTop.Controls.Add(_fieldGrid);
        rightTop.Controls.Add(regActionBar);

        rightSplit.Panel1.Controls.Add(rightTop);
        rightSplit.Panel2.Controls.Add(_packetLog);
        mainSplit.Panel1.Controls.Add(_regGrid);
        mainSplit.Panel2.Controls.Add(rightSplit);

        Controls.Add(mainSplit);
        Controls.Add(topPanel);
    }

    private void BrowseManifest()
    {
        using var ofd = new OpenFileDialog { Filter = "RegForge Manifest (*.regmap.json)|*.regmap.json|JSON (*.json)|*.json" };
        if (ofd.ShowDialog(this) == DialogResult.OK)
            LoadManifest(ofd.FileName);
    }

    private void LoadManifest(string path)
    {
        if (path.EndsWith(".hse.json", StringComparison.OrdinalIgnoreCase))
        {
            new SystemExplorerForm(path).Show(this);
            return;
        }
        _manifestPathBox.Text = path;
        ConnectAndPing();
    }

    private void ConnectAndPing()
    {
        if (string.IsNullOrWhiteSpace(_manifestPathBox.Text) || !File.Exists(_manifestPathBox.Text))
            return;

        try
        {
            _client?.Dispose();
            var manifest = RegMapManifest.LoadFromFile(_manifestPathBox.Text);
            IRfgpTransport transport;
            if (_simRadio.Checked)
            {
                _simTransport = new InMemorySimTransport(manifest);
                transport = _simTransport;
            }
            else
            {
                _simTransport = null;
                var parts = _tcpEndpointBox.Text.Split(':');
                transport = new TcpRfgpTransport(parts[0], int.Parse(parts[1], CultureInfo.InvariantCulture));
            }

            _client = new RegForgeClient(manifest, transport);
            _client.OnPacketExchange += LogPacket;

            var ping = _client.Ping();
            _pingStatusLbl.Text = ping.SchemaMatchesManifest
                ? $"CONNECTED | {manifest.Name} | Hash 0x{ping.SchemaHash:X8} MATCH"
                : $"HASH MISMATCH! HW=0x{ping.SchemaHash:X8} != File=0x{manifest.SchemaHash:X8}";
            _pingStatusLbl.ForeColor = ping.SchemaMatchesManifest ? Color.DarkGreen : Color.DarkRed;

            RefreshAllRegisters();
        }
        catch (Exception ex)
        {
            MessageBox.Show(this, ex.Message, "RegForge HSE Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void RefreshAllRegisters()
    {
        if (_client is null) return;
        int prevRow = _regGrid.SelectedRows.Count > 0 ? _regGrid.SelectedRows[0].Index : 0;
        _regGrid.Rows.Clear();

        foreach (var r in _client.Manifest.Registers)
        {
            ulong val = _client.ReadRaw(r.Offset);
            string hard = r.Hardening == "none" ? "-" : (r.Scrub ? $"{r.Hardening}+scrub" : r.Hardening);
            string dom = r.Cdc == "none" ? "bus_clk" : $"{r.ClockDomain} ({r.Cdc})";
            _regGrid.Rows.Add($"0x{r.Offset:X4}", r.Name, $"0x{val:X8}", hard, r.Lock ?? "-", dom);
        }

        var h = _client.ReadHealth();
        _healthStatusLbl.Text = $"Health: {(h.IsHealthy ? "OK" : "FAULT")} | Parity={h.ParityErrors} SBE={h.SecdedSbe} DBE={h.SecdedDbe} TMR={h.TmrMismatches} Lock={h.LockErrors} Shadow={h.ShadowErrors}";
        _healthStatusLbl.ForeColor = h.IsHealthy ? Color.DarkGreen : Color.Crimson;

        if (_regGrid.Rows.Count > 0)
        {
            int idx = Math.Clamp(prevRow, 0, _regGrid.Rows.Count - 1);
            _regGrid.Rows[idx].Selected = true;
            OnRegisterSelected();
        }
    }

    private void OnRegisterSelected()
    {
        if (_client is null || _regGrid.SelectedRows.Count == 0) return;
        string regName = _regGrid.SelectedRows[0].Cells["Name"].Value?.ToString() ?? "";
        _selectedReg = _client.Manifest.GetRegister(regName);
        ulong val = _client.ReadRaw(_selectedReg.Offset);
        _rawHexBox.Text = $"0x{val:X8}";

        _fieldGrid.Rows.Clear();
        foreach (var f in _selectedReg.Fields.OrderByDescending(x => x.Msb))
        {
            ulong fv = f.Extract(val);
            string decoded = "";
            var en = _client.Manifest.FindEnum(f.EnumType);
            if (en is not null)
            {
                var entry = en.Entries.FirstOrDefault(e => e.Value == fv);
                decoded = entry is not null ? $"{en.Name}::{entry.Name}" : $"(unknown {fv})";
            }
            if (!string.IsNullOrEmpty(f.Units)) decoded = $"{decoded} [{f.Units}]".Trim();
            _fieldGrid.Rows.Add($"[{f.Msb}:{f.Lsb}]", f.Name, f.Access.ToUpperInvariant(), $"0x{fv:X}", decoded, f.Description);
        }
    }

    private void WriteSelectedFull()
    {
        if (_client is null || _selectedReg is null) return;
        try
        {
            ulong val = ParseHex(_rawHexBox.Text);
            _client.WriteRegister(_selectedReg.Name, val, _autoUnlockChk.Checked);
            RefreshAllRegisters();
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Write Error"); }
    }

    private void WriteSelectedMasked()
    {
        if (_client is null || _selectedReg is null) return;
        try
        {
            ulong val = ParseHex(_rawHexBox.Text);
            ulong mask = ParseHex(_writeMaskBox.Text);
            _client.WriteRegisterMasked(_selectedReg.Name, mask, val, _autoUnlockChk.Checked);
            RefreshAllRegisters();
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Masked Write Error"); }
    }

    private void ApplyFieldGridEdits()
    {
        if (_client is null || _selectedReg is null) return;
        try
        {
            ulong cur = _client.ReadRaw(_selectedReg.Offset);
            ulong mask = 0;
            ulong next = cur;
            foreach (DataGridViewRow row in _fieldGrid.Rows)
            {
                string fName = row.Cells["Name"].Value?.ToString() ?? "";
                var f = _selectedReg.GetField(fName);
                if (f.Access is "ro" or "roconst") continue;
                ulong fv = ParseHex(row.Cells["Value"].Value?.ToString() ?? "0");
                if (fv != f.Extract(cur))
                {
                    next = f.Insert(next, fv);
                    mask |= f.Mask;
                }
            }
            if (mask != 0)
            {
                _client.WriteRegisterMasked(_selectedReg.Name, mask, next, _autoUnlockChk.Checked);
                RefreshAllRegisters();
            }
        }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "Field Update Error"); }
    }

    private void RunSelectedLockSequence()
    {
        if (_client is null || _selectedReg is null) return;
        string? lk = _selectedReg.IsLockRegister ? _selectedReg.Name : _selectedReg.Lock;
        if (string.IsNullOrEmpty(lk)) { MessageBox.Show(this, "Selected register has no lock associated."); return; }
        _client.Unlock(lk);
        RefreshAllRegisters();
    }

    private void SimulateSeu(string kind)
    {
        if (_simTransport is null || _selectedReg is null) return;
        _simTransport.InjectSimulatedSeu(_selectedReg.Name, kind);
        RefreshAllRegisters();
    }

    private void TriggerScrub()
    {
        if (_client is null) return;
        try { _client.TriggerEccScrub(); RefreshAllRegisters(); }
        catch (Exception ex) { MessageBox.Show(this, ex.Message, "ECC Scrub"); }
    }

    private void ExportSnapshot()
    {
        if (_client is null) return;
        using var sfd = new SaveFileDialog { Filter = "JSON Snapshot (*.json)|*.json", FileName = $"{_client.Manifest.Name}_snapshot.json" };
        if (sfd.ShowDialog(this) == DialogResult.OK)
        {
            var dump = _client.DumpAll().ToDictionary(k => k.Key, v => $"0x{v.Value:X8}");
            File.WriteAllText(sfd.FileName, System.Text.Json.JsonSerializer.Serialize(dump, new System.Text.Json.JsonSerializerOptions { WriteIndented = true }));
        }
    }

    private void LogPacket(string cmd, byte[] tx, byte[] rx)
    {
        string line = $"[{DateTime.Now:HH:mm:ss.fff}] {cmd,-10} TX({tx.Length:D2}): {Convert.ToHexString(tx)}  |  RX({rx.Length:D2}): {Convert.ToHexString(rx)}{Environment.NewLine}";
        _packetLog.AppendText(line);
    }

    private static ulong ParseHex(string s)
    {
        s = s.Trim().Replace("_", "");
        if (s.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            return ulong.Parse(s[2..], NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return ulong.Parse(s, NumberStyles.Integer, CultureInfo.InvariantCulture);
    }
}
