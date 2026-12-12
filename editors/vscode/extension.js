// RegForge VS Code Extension:
// - Live side-by-side interactive SVG Bitfield & Memory Map Preview Webview
// - Hover ASCII Bitfield Diagrams right over register names in .rfg / .cameo
// - CodeLens "Preview Bitfield Diagram" above every register declaration
// - Real-time DRC Diagnostics (when regforge CLI is available)
'use strict';

let vscode;
try { vscode = require('vscode'); } catch { vscode = null; }
const cp = require('child_process');
const fs = require('fs');
const os = require('os');
const path = require('path');

/** @type {vscode.WebviewPanel | undefined} */
let previewPanel;
/** @type {vscode.DiagnosticCollection} */
let diagCollection;

/**
 * Instant zero-dependency parser for Cameo-Reg (.rfg) & Cameo 1.0 (rf.reg/rf.field) files
 * so the side-by-side bitfield preview updates live on every keystroke with zero latency!
 */
function parseRegsQuick(text) {
  const widthM = text.match(/data_width\s*=\s*(\d+)/) || text.match(/rf\.block\([^,]+,[^,]+,\s*\d+\s*,\s*(\d+)/);
  const blockWidth = widthM ? parseInt(widthM[1], 10) : 32;
  const regs = [];

  // 1. Parse declarative Cameo-Reg (.rfg): [@reg(...)] reg NAME { field ... }
  const rfgRe = /(?:@reg\s*\(([^)]*)\)\s*)?\breg\s+(\w+)\s*\{([^{}]*)\}/g;
  let m;
  let autoOff = 0;
  const stride = Math.max(1, Math.ceil(blockWidth / 8));
  while ((m = rfgRe.exec(text)) !== null) {
    const attrs = m[1] || '';
    const name = m[2];
    const body = m[3];
    const line = text.slice(0, m.index).split('\n').length - 1;
    const offM = attrs.match(/offset\s*=\s*(0x[0-9a-fA-F_]+|\d+)/);
    const rnM = attrs.match(/reg_num\s*=\s*(\d+)/);
    const off = offM ? parseInt(offM[1].replace(/_/g, ''), 0) : (rnM ? parseInt(rnM[1], 10) * stride : autoOff);
    const hardM = attrs.match(/hardening\s*=\s*"([^"]+)"/);
    const fields = [];
    let nextBit = 0;
    const fRe = /\bfield\s+(\w+)\s*(?:\[\s*(\d+)(?:\s*:\s*(\d+))?\s*\]|\(\s*(\d+)\s*\))?\s*:\s*(\w+)(?:[^\n]*)/g;
    let fm;
    while ((fm = fRe.exec(body)) !== null) {
      let msb, lsb;
      if (fm[2] !== undefined) {
        const a = parseInt(fm[2], 10);
        const b = fm[3] !== undefined ? parseInt(fm[3], 10) : a;
        msb = Math.max(a, b); lsb = Math.min(a, b);
      } else if (fm[4] !== undefined) {
        const w = Math.max(1, parseInt(fm[4], 10));
        lsb = nextBit; msb = nextBit + w - 1;
      } else {
        lsb = nextBit; msb = nextBit;
      }
      nextBit = Math.max(nextBit, msb + 1);
      const rest = fm[0];
      const uM = rest.match(/units\s*=\s*"([^"]+)"/);
      const prM = rest.match(/phys_range\s*=\s*([-\d.]+)\.\.([-\d.]+)/);
      fields.push({
        name: fm[1], msb, lsb, access: fm[5].toUpperCase(),
        units: uM ? uM[1] : '', physRange: prM ? `${prM[1]}..${prM[2]}` : ''
      });
    }
    regs.push({ name, offset: off, width: blockWidth, hardening: hardM ? hardM[1] : 'none', line, fields });
    autoOff = Math.max(autoOff, off + stride);
  }

  // 2. Parse Cameo 1.0 script calls: rf.reg("NAME", offset, ...) + rf.field / rf.field_phys
  if (regs.length === 0 && text.includes('rf.reg(')) {
    const lines = text.split('\n');
    let cur = null;
    lines.forEach((ln, idx) => {
      const rm = ln.match(/rf\.reg\(\s*"([^"]+)"\s*(?:,\s*(0x[0-9a-fA-F_]+|-?\d+))?/);
      if (rm) {
        const off = rm[2] && !rm[2].startsWith('-') ? parseInt(rm[2].replace(/_/g, ''), 0) : autoOff;
        cur = { name: rm[1], offset: off, width: blockWidth, hardening: 'cameo', line: idx, fields: [] };
        regs.push(cur);
        autoOff = off + stride;
      } else if (cur && ln.includes('rf.field_phys(')) {
        const fm = ln.match(/rf\.field_phys\(\s*"([^"]+)"\s*,\s*(\d+)\s*,\s*(\d+)\s*,\s*"([^"]+)"\s*,[^,]+,\s*([^,]+),\s*([^,]+),\s*"([^"]+)"/);
        if (fm) {
          cur.fields.push({
            name: fm[1], msb: Math.max(+fm[2], +fm[3]), lsb: Math.min(+fm[2], +fm[3]),
            access: fm[4].toUpperCase(), units: fm[7], physRange: `${fm[5].trim()}..${fm[6].trim()}`
          });
        }
      } else if (cur && ln.includes('rf.field(')) {
        const fm = ln.match(/rf\.field\(\s*"([^"]+)"\s*,\s*(-?\d+)\s*,\s*(-?\d+)\s*,\s*"([^"]+)"/);
        if (fm) {
          const a = Math.max(0, +fm[2]), b = Math.max(0, +fm[3]);
          cur.fields.push({ name: fm[1], msb: Math.max(a, b), lsb: Math.min(a, b), access: fm[4].toUpperCase(), units: '', physRange: '' });
        }
      } else if (ln.includes('rf.end_reg(')) {
        cur = null;
      }
    });
  }

  return { blockWidth, regs };
}

/** Build contiguous MSB..LSB segments including reserved gaps. */
function buildSegments(reg) {
  const ordered = [...reg.fields].sort((a, b) => b.msb - a.msb);
  const segs = [];
  let cursor = reg.width - 1;
  for (const f of ordered) {
    if (f.msb < cursor) segs.push({ hi: cursor, lo: f.msb + 1, name: 'rsvd', access: '--', units: '', physRange: '' });
    segs.push({ hi: f.msb, lo: f.lsb, name: f.name, access: f.access, units: f.units, physRange: f.physRange });
    cursor = f.lsb - 1;
  }
  if (cursor >= 0) segs.push({ hi: cursor, lo: 0, name: 'rsvd', access: '--', units: '', physRange: '' });
  return segs;
}

/** Render crisp ASCII bitfield diagram for Hover tooltips! */
function renderAsciiBitfield(reg) {
  const segs = buildSegments(reg);
  const ctr = (s, w) => {
    if (s.length >= w) return s.slice(0, w);
    const pad = w - s.length, l = Math.floor(pad / 2);
    return ' '.repeat(l) + s + ' '.repeat(pad - l);
  };
  const out = [`${reg.name} @ 0x${reg.offset.toString(16).toUpperCase()} (${reg.width}-bit)`];
  for (let i = 0; i < segs.length; i += 6) {
    const row = segs.slice(i, i + 6);
    const ws = row.map(s => {
      const b = s.hi === s.lo ? `[${s.hi}]` : `[${s.hi}:${s.lo}]`;
      return Math.max(6, b.length + 2, s.name.length + 2, s.access.length + 2);
    });
    const border = '+' + ws.map(w => '-'.repeat(w)).join('+') + '+';
    out.push(border);
    out.push('|' + row.map((s, k) => ctr(s.hi === s.lo ? `[${s.hi}]` : `[${s.hi}:${s.lo}]`, ws[k])).join('|') + '|');
    out.push(border);
    out.push('|' + row.map((s, k) => ctr(s.name, ws[k])).join('|') + '|');
    out.push('|' + row.map((s, k) => ctr(s.access, ws[k])).join('|') + '|');
    out.push(border);
  }
  return out.join('\n');
}

function accColor(acc) {
  if (acc === '--') return '#1e293b';
  if (acc === 'RO' || acc === 'RO_CONST') return '#0f766e';
  if (acc.startsWith('W1') || acc.startsWith('W0')) return '#9a3412';
  if (acc === 'WO' || acc === 'WO1') return '#6b21a8';
  return '#1d4ed8';
}

function esc(s) {
  return String(s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
}

function renderBitfieldSvg(reg) {
  const segs = buildSegments(reg);
  const totalW = 760, padX = 12, boxY = 26, boxH = 52;
  const usableW = totalW - 2 * padX;
  const bitW = usableW / Math.max(1, reg.width);
  let x = padX;
  let body = '';
  for (const s of segs) {
    const bw = (s.hi - s.lo + 1) * bitW;
    const fill = accColor(s.access);
    const bitLbl = s.hi === s.lo ? `${s.hi}` : `${s.hi}:${s.lo}`;
    body += `<text x="${(x + bw / 2).toFixed(1)}" y="18" fill="#94a3b8" font-size="10" text-anchor="middle" font-family="monospace">${bitLbl}</text>`;
    body += `<rect x="${x.toFixed(1)}" y="${boxY}" width="${Math.max(4, bw - 1).toFixed(1)}" height="${boxH}" rx="4" fill="${fill}" stroke="#475569"/>`;
    const maxChars = Math.max(2, Math.floor(bw / 6.8));
    const lbl = s.name.length > maxChars ? s.name.slice(0, maxChars - 1) + '…' : s.name;
    body += `<text x="${(x + bw / 2).toFixed(1)}" y="${boxY + 23}" fill="#f8fafc" font-size="11" font-weight="700" text-anchor="middle">${esc(lbl)}</text>`;
    body += `<text x="${(x + bw / 2).toFixed(1)}" y="${boxY + 40}" fill="#cbd5e1" font-size="9.5" text-anchor="middle">${esc(s.access)}</text>`;
    x += bw;
  }
  return `<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 ${totalW} 90" width="100%" style="max-width:${totalW}px;">${body}</svg>`;
}

function renderPreviewHtml(doc, focusReg) {
  const { blockWidth, regs } = parseRegsQuick(doc.getText());
  const cards = regs.map(r => {
    const rows = r.fields.slice().sort((a, b) => b.msb - a.msb).map(f => {
      const phys = f.physRange ? `<span class="badge phys">${esc(f.physRange)} ${esc(f.units)}</span>` : (f.units ? `<span class="badge">${esc(f.units)}</span>` : '');
      return `<tr><td><code>[${f.msb === f.lsb ? f.msb : f.msb + ':' + f.lsb}]</code></td><td><strong>${esc(f.name)}</strong></td><td><code>${esc(f.access)}</code></td><td>${phys}</td></tr>`;
    }).join('');
    return `
      <section class="card" id="reg-${esc(r.name)}">
        <div class="card-hdr">
          <h3>${esc(r.name)} <span class="off">@ 0x${r.offset.toString(16).toUpperCase().padStart(3, '0')}</span></h3>
          ${r.hardening && r.hardening !== 'none' ? `<span class="badge ecc">${esc(r.hardening.toUpperCase())}</span>` : ''}
        </div>
        <div class="svg-wrap">${renderBitfieldSvg(r)}</div>
        <table><thead><tr><th>Bits</th><th>Field</th><th>Access</th><th>Units / Range</th></tr></thead><tbody>${rows}</tbody></table>
      </section>`;
  }).join('\n');

  const scrollScript = focusReg
    ? `<script>const el = document.getElementById('reg-${esc(focusReg)}'); if (el) el.scrollIntoView({behavior:'smooth', block:'start'});</script>`
    : '';

  return `<!DOCTYPE html>
<html><head><meta charset="utf-8"><style>
  body { background:#0b1120; color:#e2e8f0; font-family:'Segoe UI',system-ui,sans-serif; margin:0; padding:16px 20px; }
  header { border-bottom:1px solid #1e293b; padding-bottom:10px; margin-bottom:16px; display:flex; justify-content:space-between; align-items:center; }
  h2 { margin:0; font-size:17px; color:#f8fafc; }
  .meta { color:#94a3b8; font-size:12px; }
  .card { background:#0f172a; border:1px solid #1e293b; border-radius:8px; padding:14px 16px; margin-bottom:14px; }
  .card-hdr { display:flex; justify-content:space-between; align-items:center; margin-bottom:8px; }
  h3 { margin:0; font-size:15px; color:#f8fafc; }
  .off { color:#38bdf8; font-family:monospace; font-size:13px; margin-left:6px; }
  .svg-wrap { overflow-x:auto; margin:6px 0 10px; }
  table { width:100%; border-collapse:collapse; font-size:12.5px; }
  th, td { text-align:left; padding:5px 8px; border-bottom:1px solid #1e293b; }
  th { color:#94a3b8; font-size:11px; text-transform:uppercase; }
  code { color:#7dd3fc; font-family:Consolas,monospace; }
  .badge { display:inline-block; padding:2px 7px; border-radius:999px; font-size:11px; background:#1e3a8a; color:#bfdbfe; font-weight:600; }
  .badge.ecc { background:#065f46; color:#a7f3d0; }
  .badge.phys { background:#7c2d12; color:#fed7aa; }
</style></head><body>
  <header>
    <div><h2>RegForge Live Bitfield Preview</h2><div class="meta">${esc(path.basename(doc.fileName))} &bull; ${blockWidth}-bit &bull; ${regs.length} registers</div></div>
  </header>
  ${cards || '<p class="meta">No register declarations found yet. Add a <code>reg NAME { field ... }</code> or <code>rf.reg(...)</code> block.</p>'}
  ${scrollScript}
</body></html>`;
}

function runCliDiagnostics(doc) {
  const cli = vscode.workspace.getConfiguration('regforge').get('cliPath');
  if (!cli || !doc.fileName) return;
  cp.execFile(cli, ['validate', doc.fileName, '--diagnostics-format', 'json'], { timeout: 10000 }, (_err, stdout) => {
    try {
      const items = JSON.parse(stdout || '[]');
      const vsDiags = items.map(d => {
        const ln = Math.max(0, (d.line || 1) - 1);
        const col = Math.max(0, (d.column || 1) - 1);
        const range = new vscode.Range(ln, col, ln, col + 12);
        const sev = d.severity === 'warning' ? vscode.DiagnosticSeverity.Warning : vscode.DiagnosticSeverity.Error;
        const vd = new vscode.Diagnostic(range, `[${d.code}] ${d.message}`, sev);
        vd.source = 'RegForge';
        return vd;
      });
      diagCollection.set(doc.uri, vsDiags);
    } catch { /* ignore non-JSON output */ }
  });
}

function openOrUpdatePreview(doc, focusReg) {
  if (!doc) return;
  if (!previewPanel) {
    previewPanel = vscode.window.createWebviewPanel(
      'regforgeBitfieldPreview',
      `Bitfields: ${path.basename(doc.fileName)}`,
      vscode.ViewColumn.Beside,
      { enableScripts: true, retainContextWhenHidden: true }
    );
    previewPanel.onDidDispose(() => { previewPanel = undefined; });
  } else {
    previewPanel.title = `Bitfields: ${path.basename(doc.fileName)}`;
  }
  previewPanel.webview.html = renderPreviewHtml(doc, focusReg);
}

function activate(context) {
  diagCollection = vscode.languages.createDiagnosticCollection('regforge');
  context.subscriptions.push(diagCollection);

  context.subscriptions.push(
    vscode.commands.registerCommand('regforge.openPreview', (focusReg) => {
      const ed = vscode.window.activeTextEditor;
      if (ed) openOrUpdatePreview(ed.document, typeof focusReg === 'string' ? focusReg : undefined);
    }),
    vscode.commands.registerCommand('regforge.validateFile', () => {
      const ed = vscode.window.activeTextEditor;
      if (ed) runCliDiagnostics(ed.document);
    }),
    vscode.workspace.onDidChangeTextDocument(e => {
      if (previewPanel && (e.document.fileName.endsWith('.rfg') || e.document.fileName.endsWith('.cameo'))) {
        openOrUpdatePreview(e.document);
      }
    }),
    vscode.workspace.onDidSaveTextDocument(doc => {
      if (doc.fileName.endsWith('.rfg') || doc.fileName.endsWith('.cameo')) {
        if (previewPanel) openOrUpdatePreview(doc);
        runCliDiagnostics(doc);
      }
    }),
    vscode.window.onDidChangeActiveTextEditor(ed => {
      if (previewPanel && ed && (ed.document.fileName.endsWith('.rfg') || ed.document.fileName.endsWith('.cameo'))) {
        openOrUpdatePreview(ed.document);
      }
    }),
    // Hover provider: renders crisp ASCII bitfield diagram right in the VS Code hover popup!
    vscode.languages.registerHoverProvider([{ pattern: '**/*.rfg' }, { pattern: '**/*.cameo' }], {
      provideHover(doc, pos) {
        const wordRange = doc.getWordRangeAtPosition(pos);
        if (!wordRange) return;
        const word = doc.getText(wordRange);
        const { regs } = parseRegsQuick(doc.getText());
        const hit = regs.find(r => r.name.toLowerCase() === word.toLowerCase());
        if (!hit) return;
        const md = new vscode.MarkdownString();
        md.appendCodeblock(renderAsciiBitfield(hit), 'text');
        return new vscode.Hover(md, wordRange);
      }
    }),
    // CodeLens provider: clickable "Preview Bitfield Diagram" right above every register!
    vscode.languages.registerCodeLensProvider([{ pattern: '**/*.rfg' }, { pattern: '**/*.cameo' }], {
      provideCodeLenses(doc) {
        const { regs } = parseRegsQuick(doc.getText());
        return regs.map(r => new vscode.CodeLens(
          new vscode.Range(r.line, 0, r.line, 0),
          { title: `$(open-preview) Preview ${r.name} Bitfield (0x${r.offset.toString(16).toUpperCase()})`, command: 'regforge.openPreview', arguments: [r.name] }
        ));
      }
    })
  );
}

function deactivate() {
  if (previewPanel) previewPanel.dispose();
}

module.exports = { activate, deactivate, parseRegsQuick, renderAsciiBitfield };
