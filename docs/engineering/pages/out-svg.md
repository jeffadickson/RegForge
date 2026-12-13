# SVG diagrams

[Manual](index.md) · Publishing and exchange

Choose the block memory map for address planning and a field diagram for bit allocation. Keep the generated filenames when the Markdown datasheet links them.

## Generate this target

Use the [checkout setup](index.md) with a fresh destination.

```powershell
dotnet $cli generate examples/01_spacecraft_telemetry.rfg -o $out --emit svg
```

Open [`docs/svg/spacecraft_ctrl_memory_map.svg`](https://github.com/jeffadickson/RegForge/blob/main/examples/output/spacecraft_ctrl/docs/svg/spacecraft_ctrl_memory_map.svg) in the complete [example 01](design-01.md) bundle. The isolated selection produced 31 files for this input. See the file list below.

- `docs/svg/adc_ctrl.svg`
- `docs/svg/adc_sample_cnt.svg`
- `docs/svg/attitude_ref.svg`
- `docs/svg/boot_cfg_lock.svg`
- `docs/svg/ch_0_threshold.svg`
- `docs/svg/ch_1_threshold.svg`
- `docs/svg/ch_2_threshold.svg`
- `docs/svg/ch_3_threshold.svg`
- `docs/svg/flight_ctrl.svg`
- `docs/svg/flight_lock.svg`
- `docs/svg/gpio_atomic.svg`
- `docs/svg/irq_status.svg`
- `docs/svg/nav_gain.svg`
- `docs/svg/pyro_arm.svg`
- `docs/svg/rf_cmd_mbox.svg`
- `docs/svg/rf_err_counters.svg`
- `docs/svg/rf_fault_addr.svg`
- `docs/svg/rf_health_flags.svg`
- `docs/svg/rf_magic_id.svg`
- `docs/svg/rf_pkt_commit.svg`
- `docs/svg/rf_pkt_data.svg`
- `docs/svg/rf_pkt_hdr.svg`
- `docs/svg/rf_schema_hash.svg`
- `docs/svg/rf_scrub_ctrl.svg`
- `docs/svg/rf_sec_counters.svg`
- `docs/svg/rf_trigger.svg`
- `docs/svg/sensor_cfg.svg`
- `docs/svg/spacecraft_ctrl_architecture.svg`
- `docs/svg/spacecraft_ctrl_memory_map.svg`
- `docs/svg/spacecraft_ctrl_rfgp_frame.svg`
- `docs/svg/telem_fifo.svg`

## Integration check

Inspect a dense field layout at its final display size. Compare labels against the logical bit numbering and verify that names remain readable when printed. Update the source description or renderer for repeatable corrections.

## Compiler reference

- CLI spellings include `svg`. In C# select `EmitTargets.Svg`.
- [Generator source](https://github.com/jeffadickson/RegForge/blob/main/src/RegForge.Core/Generators/Docs/SvgBitfieldRenderer.cs) and [draft contract RF-EMIT-SVG](traceability.md)
- [Verification scope](evidence.md) for the selector and examples
