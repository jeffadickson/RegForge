using System.Globalization;
using RegForge.Hse;

namespace RegForge.GuiDemo;

/// <summary>Explore the byte map, including address stride, packed bits and unallocated positions.</summary>
internal sealed partial class SystemExplorerForm
{
    private readonly TreeView _tree = new() { Dock = DockStyle.Fill, HideSelection = false, ShowNodeToolTips = true };
    private readonly TextBox _search = new() { Dock = DockStyle.Fill, PlaceholderText = "Filter paths or enter a byte address such as 0x80000010" };
    private readonly DataGridView _addresses = Grid("Physical address", "Local", "Path", "Kind", "Used bits");
    private readonly DataGridView _bits = Grid();
    private readonly Label _detail = new() { Dock = DockStyle.Fill, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly Label _scope = new() { AutoSize = true, Padding = new Padding(7) };
    private readonly Button _watchField = new() { Text = "Watch field", AutoSize = true, Enabled = false };
    private readonly Button _watchWord = new() { Text = "Watch register", AutoSize = true, Enabled = false };
    private IReadOnlyList<ExplorerWord> _all = [];
    private ExplorerWord[] _visible = [];
    private ExplorerWord? _selection;
    private ExplorerField? _field;
    private bool _binding;
    private readonly TextBox _raw = new() { PlaceholderText = "Raw or 0x…", Width = 112, Enabled = false };
    private readonly Button _edit = new() { Text = "Preview field edit…", Enabled = false, AutoSize = true };

    private Control BuildMap()
    {
        var split = new SplitContainer { Size = new(1120, 650), SplitterDistance = 224, Dock = DockStyle.Fill };
        split.Panel1.Controls.Add(_tree);
        var frame = Stack();
        frame.RowCount = 5;
        frame.RowStyles[1].Height = 60;
        frame.RowStyles.Add(new(SizeType.AutoSize));
        // Keep at least one address row visible when toolbar text wraps.
        frame.RowStyles.Add(new(SizeType.Percent, 40));
        frame.RowStyles.Add(new(SizeType.Absolute, 44));
        frame.Controls.Add(_search, 0, 0);
        frame.Controls.Add(_addresses, 0, 1);
        frame.Controls.Add(Bar(_watchWord, _watchField, _raw, _edit, _scope), 0, 2);
        frame.Controls.Add(_bits, 0, 3);
        frame.Controls.Add(_detail, 0, 4);
        split.Panel2.Controls.Add(frame);

        // Keep the address table virtual. Large systems otherwise allocate one cell per word and column.
        _addresses.VirtualMode = true;
        _addresses.CellValueNeeded += (_, e) =>
        {
            if ((uint)e.RowIndex >= (uint)_visible.Length) return;
            var w = _visible[e.RowIndex];
            e.Value = e.ColumnIndex switch
            {
                0 => $"0x{w.Address:X8}",
                1 => $"0x{w.Offset:X}",
                2 => w.Path,
                3 => w.Depth > 1 ? $"{w.Kind} × {w.Depth}" : w.Kind,
                4 => $"{w.Fields.Sum(f => f.High - f.Low + 1)} / {w.Width}",
                _ => ""
            };
        };
        _addresses.CurrentCellChanged += (_, _) => { if (!_binding) SelectWord(); };
        _addresses.CellDoubleClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && _watchWord.Enabled) _watchWord.PerformClick();
        };
        _tree.AfterSelect += (_, _) => { if (!_binding) Filter(); };
        _search.TextChanged += (_, _) => { if (!_binding) Filter(); };

        _bits.SelectionMode = DataGridViewSelectionMode.CellSelect;
        _bits.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        _bits.RowTemplate.Height = 40;
        _bits.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
        _bits.AccessibleName = "Physical bits by field, most significant bit first";
        for (int bit = 15; bit >= 0; bit--)
        {
            var column = new DataGridViewTextBoxColumn
            {
                SortMode = DataGridViewColumnSortMode.NotSortable, MinimumWidth = 44,
                HeaderText = "+" + bit.ToString(CultureInfo.InvariantCulture)
            };
            _bits.Columns.Add(column);
        }
        void FitBits()
        {
            int height = Math.Max(40, 2 * _bits.Font.Height + 10);
            _bits.RowTemplate.Height = height;
            foreach (DataGridViewRow row in _bits.Rows) row.Height = height;
            foreach (DataGridViewColumn column in _bits.Columns)
                column.MinimumWidth = TextRenderer.MeasureText("ENABLE", _bits.Font).Width + 6;
        }
        FitBits();
        _bits.FontChanged += (_, _) => FitBits();
        _bits.CurrentCellChanged += (_, _) => { if (!_binding) SelectField(); };
        _watchField.Click += async (_, _) =>
        {
            if (_selection != null && _field != null)
            {
                string path = _selection.Path + "." + _field.Name;
                await RunAsync(ct => WatchAsync(path, ct));
            }
        };
        _watchWord.Click += async (_, _) =>
        {
            if (_selection is { } word) await RunAsync(ct => WatchAsync(word.Path, ct));
        };
        _edit.Click += async (_, _) => await RunAsync(PreviewFieldAsync);
        return split;
    }

    private void PopulateMap(IReadOnlyList<ExplorerWord> words)
    {
        _all = words;
        _binding = true;
        _tree.BeginUpdate();
        try
        {
            _search.Clear();
            _tree.Nodes.Clear();
            var root = _tree.Nodes.Add("", "All endpoints");
            foreach (string path in words.Select(w => w.Endpoint).Concat(Session.Reservations.Select(r => r.Path))
                .Distinct(StringComparer.OrdinalIgnoreCase))
            {
                var node = root;
                string prefix = "";
                foreach (string part in path.Split('.'))
                {
                    prefix = prefix.Length == 0 ? part : prefix + "." + part;
                    node = node.Nodes[prefix] ?? node.Nodes.Add(prefix, part);
                    node.ToolTipText = prefix;
                }
            }
            foreach (var reservation in Session.Reservations)
            {
                var item = root.Nodes.Find(reservation.Path, true).Single();
                item.Text += "  ·  reserved";
                item.ToolTipText = $"0x{reservation.Address:X8}   {reservation.Size} bytes";
                item.Tag = reservation;
                item.ForeColor = Color.DarkSlateGray;
            }
            root.Expand();
            _tree.SelectedNode = root;
        }
        finally { _tree.EndUpdate(); _binding = false; }
        Filter();
    }

    private void Filter()
    {
        string prefix = _tree.SelectedNode?.Name ?? "";
        string term = _search.Text.Trim();
        bool addressQuery = term.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        if (addressQuery) prefix = ""; // physical lookup spans the complete map
        bool Match(ExplorerWord word)
        {
            if (addressQuery)
            {
                if (!ulong.TryParse(term.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ulong address)
                    || address < word.Address || word.Stride == 0) return false;
                ulong delta = address - word.Address;
                return delta / word.Stride < (ulong)Math.Max(1, word.Depth) && delta % word.Stride < (ulong)((word.Width + 7) / 8);
            }
            return (prefix.Length == 0 || word.Path.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase)) &&
                (word.Path.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                    word.Fields.Any(f => (word.Path + "." + f.Name).Contains(term, StringComparison.OrdinalIgnoreCase)));
        }
        _binding = true;
        try
        {
            _visible = _all.Where(Match).ToArray();
            _addresses.RowCount = _visible.Length;
            if (_visible.Length > 0) _addresses.CurrentCell = _addresses[0, 0];
            _addresses.Invalidate();
        }
        finally { _binding = false; }
        SelectWord();
    }

    private static readonly Color[] Palette =
    [
        Color.FromArgb(193, 225, 248), Color.FromArgb(174, 233, 211),
        Color.FromArgb(250, 220, 160), Color.FromArgb(220, 207, 244)
    ];

    private void SelectWord()
    {
        int index = _addresses.CurrentCell?.RowIndex ?? -1;
        _selection = (uint)index < (uint)_visible.Length ? _visible[index] : null;
        _binding = true;
        try
        {
            _watchWord.Enabled = _selection?.CanWatch == true;
            _watchField.Enabled = _raw.Enabled = _edit.Enabled = false;
            _raw.Clear();
            _field = null;
            _bits.Rows.Clear();
            if (_selection is not { } w)
            {
                var reserved = _tree.SelectedNode?.Tag as SocReservation;
                string query = _search.Text.Trim();
                bool address = query.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
                if (address && ulong.TryParse(query.AsSpan(2), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out var location))
                {
                    reserved = Session.Reservations.FirstOrDefault(r => location >= r.Address && location - r.Address < r.Size);
                    _scope.Text = $"Unmapped byte 0x{location:X8}";
                }
                else _scope.Text = address ? "Enter a hexadecimal byte address" : "No matching register";
                _detail.Text = "";
                if (reserved != null)
                {
                    _scope.Text = reserved.Path + "  ·  Reserved";
                    _detail.Text = $"0x{reserved.Address:X8} – 0x{reserved.Address + (reserved.Size - 1):X8}    {reserved.Size} bytes";
                }
                return;
            }
            _scope.Text = $"Reset 0x{w.Reset:X}    Stride {w.Stride} B    " +
                (w.RestoreMask != 0 ? "Restorable" : w.CanWatch ? "Watch only" : "Dedicated access");
            if (w.Group != null) _scope.Text += "    " + w.Group;
            DataGridViewCell? first = null;
            for (int row = (w.Width - 1) / 16; row >= 0; row--)
            {
                int added = _bits.Rows.Add();
                for (int col = 0; col < 16; col++)
                {
                    int bit = row * 16 + 15 - col;
                    var cell = _bits[col, added];
                    if (bit >= w.Width) { cell.Style.BackColor = SystemColors.Control; continue; }
                    var f = w.Fields.FirstOrDefault(field => bit >= field.Low && bit <= field.High);
                    cell.Tag = f;
                    cell.Value = $"{bit}\n{f?.Name ?? "—"}";
                    cell.ToolTipText = f == null ? $"Bit {bit} is unallocated" :
                        $"{w.Path}.{f.Name} [{f.High}:{f.Low}]  {f.Access.ToUpperInvariant()}\n{f.Description}";
                    cell.Style.ForeColor = Color.FromArgb(20, 35, 50);
                    if (f == null) cell.Style.BackColor = Color.FromArgb(235, 238, 242);
                    else
                    {
                        first ??= cell;
                        int i = w.Fields.TakeWhile(candidate => candidate != f).Count();
                        cell.Style.BackColor = Palette[i % Palette.Length];
                    }
                }
            }
            _bits.CurrentCell = first;
        }
        finally { _binding = false; }
        SelectField();
    }

    private async Task PreviewFieldAsync(CancellationToken ct)
    {
        if (_selection == null || _field == null) return;
        ClearPreview();
        string value = _raw.Text.Trim();
        bool hex = value.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        if (!ulong.TryParse(value.AsSpan(hex ? 2 : 0), hex ? NumberStyles.HexNumber : NumberStyles.None,
            CultureInfo.InvariantCulture, out var raw))
        {
            Report("Enter an unsigned decimal or hexadecimal raw value.", true);
            return;
        }
        string path = _selection.Path + "." + _field.Name;
        var reply = await Session.ExecuteAsync(ExplorerOperation.Compare, new(path, Raw: raw), ct);
        if (!Check(reply)) return;
        ShowPreview(reply, reply.Configuration!, path, false);
        _tabs.SelectedIndex = 2;
    }

    private void SelectField()
    {
        _field = _bits.CurrentCell?.Tag as ExplorerField;
        if (_selection is not { } w) return;
        _raw.Clear();
        _edit.Enabled = _raw.Enabled = w.RestoreMask != 0 && _field != null;
        _watchField.Enabled = w.CanWatch && _field != null;
        _detail.Text = _field is { } f
            ? $"{w.Path}.{f.Name}  [{f.High}:{f.Low}]   {f.Access.ToUpperInvariant()}  {f.Units}   {f.Description}"
            : $"{w.Path}   No field assigned here.";
        _tips.SetToolTip(_detail, _detail.Text);
    }
}
