# Importing SystemRDL

[Manual](index.md) · Compiler and host workflows

Use a small peripheral to establish the importer’s behavior before converting a library. This example declares endianness, a parity property and a pulse field. Preserve the original RDL as the reference when comparing generated outputs.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session.

```powershell
dotnet $cli inspect examples/04_sensor_hub.rdl
```

## What to check

Run the command below, then inspect CTRL at offset zero. Check that ENABLE and OSR occupy the low four bits and TRIG is a pulse. Follow with IRQ_STAT. A field’s write behavior is as important as its mask. Qualify extensions one construct at a time.

## Inside the example

The declared string property `rf_hardening` applies to the entire register. Native export preserves even and odd parity, both SECDED encodings, TMR and shadow protection. The external elaborator carries this declaration as metadata. A consuming tool must implement its meaning. The older register-level spelling `paritycheck = true` is a native input extension. Standard SystemRDL uses that property on fields.

[examples/04_sensor_hub.rdl, line 2](https://github.com/jeffadickson/RegForge/blob/main/examples/04_sensor_hub.rdl#L2)

```text
property rf_hardening { type = string; component = reg; };
addrmap sensor_hub {
    littleendian;
    lsb0;

    reg {
        name = "Control Register";
        desc = "Main sensor hub control with parity check enabled";
        rf_hardening = "parity_even";
        field {
            sw = rw;
            hw = r;
            desc = "Enable sensor acquisition engine";
        } ENABLE[0:0] = 0;
        field {
            sw = rw;
            hw = r;
            desc = "Oversampling ratio";
        } OSR[3:1] = 2;
        field {
            sw = w;
            singlepulse = true;
            desc = "Trigger single conversion";
        } TRIG[4:4] = 0;
    } CTRL @ 0x00;
```

Continue with [04 · Checking a SystemRDL import](design-04.md).
