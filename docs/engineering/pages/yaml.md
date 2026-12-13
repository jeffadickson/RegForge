# Importing YAML

[Manual](index.md) · Compiler and host workflows

Preserve the hierarchy from register to field. Quote bit ranges, keep reset values numeric and distinguish a register offset from a bit index. The example puts hardening at register scope and access at field scope.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session.

```powershell
dotnet $cli validate examples/05_uart_peripheral.yaml
```

## What to check

Check the generated CTRL reset against TX_EN and RX_EN. Alter a copy to give two fields the same bit, then validate it. A field overlap should trigger DRC063. If validation fails before design checks, inspect indentation and list boundaries first.

## Inside the example

[examples/05_uart_peripheral.yaml, line 10](https://github.com/jeffadickson/RegForge/blob/main/examples/05_uart_peripheral.yaml#L10)

```text
registers:
  - name: CTRL
    offset: 0x00
    hardening: tmr
    scrub: true
    description: "UART control register (TMR hardened)"
    fields:
      - name: TX_EN
        bits: "0"
        access: rw
        reset: 1
        description: "Enable UART transmitter"
      - name: RX_EN
        bits: "1"
        access: rw
        reset: 1
        description: "Enable UART receiver"
      - name: PARITY_MODE
        bits: "3:2"
        access: rw
        reset: 0
```

Continue with [05 · Reviewing a YAML peripheral](design-05.md).
