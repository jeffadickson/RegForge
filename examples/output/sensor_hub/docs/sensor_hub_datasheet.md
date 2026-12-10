# `sensor_hub` — Hardware Register Datasheet

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `1.0.0` |
| Schema Hash (CRC-32) | `0x3943EEB6` |
| Address / Data Width | `12`-bit / `32`-bit |
| Bus Interfaces | `Direct, Axi4Lite` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `PackedViews` / `Generic` |
| Debug UART (RFGP v1) | Disabled |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`CTRL`](#ctrl) | `0x4` | ParityEven | `ByteStrobe` | — | `bus_clk` | Main sensor hub control with parity check enabled |
| `0x4` | [`CAL_COEFF`](#cal_coeff) | `0x10000` | SecdedHsiao | `ByteStrobe` | — | `bus_clk` | SECDED protected calibration factor |
| `0x8` | [`IRQ_STAT`](#irq_stat) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Write-1-to-clear interrupt flags |

## Register Definitions

### `CTRL`

- **Offset:** `0x0` | **Reset:** `0x4` | **Hardening:** `ParityEven` | **Write Mask:** `ByteStrobe`

Main sensor hub control with parity check enabled

![CTRL Bitfield](svg/ctrl.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[4]` | `TRIG` | `W1P` | `READ` | `0x0` | Trigger single conversion |
| `[3:1]` | `OSR` | `RW` | `READ` | `0x2` | Oversampling ratio |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x0` | Enable sensor acquisition engine |

### `CAL_COEFF`

- **Offset:** `0x4` | **Reset:** `0x10000` | **Hardening:** `SecdedHsiao` | **Write Mask:** `ByteStrobe`

SECDED protected calibration factor

![CAL_COEFF Bitfield](svg/cal_coeff.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:0]` | `GAIN` | `RW` | `READ` | `0x10000` | Calibration gain |

### `IRQ_STAT`

- **Offset:** `0x8` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Write-1-to-clear interrupt flags

![IRQ_STAT Bitfield](svg/irq_stat.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[1]` | `OVERFLOW` | `W1C` | `READ` | `0x0` | FIFO overflow interrupt |
| `[0]` | `DATA_RDY` | `W1C` | `READ` | `0x0` | Data ready interrupt |

