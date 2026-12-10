# `minimal_gpio` — Hardware Register Datasheet

Minimal Direct-Bus GPIO & PWM Peripheral with Atomic Write-Mask

## Block Configuration

| Property | Value |
| :--- | :--- |
| Version | `1.0.0` |
| Schema Hash (CRC-32) | `0xC2D95A5F` |
| Address / Data Width | `8`-bit / `32`-bit |
| Bus Interfaces | `Direct` |
| Endianness / Bit Order | Logical `Little`, Bus `Little`, BitOrder `Lsb0` |
| Bit Packing / Vendor | `PackedViews` / `Generic` |
| Debug UART (RFGP v1) | Disabled |

## Memory Map

| Offset | Register | Reset | Hardening | Write Mask | Lock | Clock Domain | Description |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| `0x0` | [`GPIO_OUT`](#gpio_out) | `0x0` | — | `UpperHalf` | — | `bus_clk` | Atomic GPIO Output Register (upper 16 bits = write enable mask for lower 16 bits) |
| `0x4` | [`GPIO_DIR`](#gpio_dir) | `0xFF` | — | `UpperHalf` | — | `bus_clk` | GPIO Direction Control (1 = output, 0 = input) |
| `0x8` | [`GPIO_IN`](#gpio_in) | `0x0` | — | `ByteStrobe` | — | `bus_clk` | Live GPIO Input Pin State |
| `0xC` | [`PWM_CFG`](#pwm_cfg) | `0x3FF8000` | — | `ByteStrobe` | — | `bus_clk` | PWM Period & Duty Cycle |

## Register Definitions

### `GPIO_OUT`

- **Offset:** `0x0` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `UpperHalf`

Atomic GPIO Output Register (upper 16 bits = write enable mask for lower 16 bits)

![GPIO_OUT Bitfield](svg/gpio_out.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `PINS` | `RW` | `READ` | `0x0` |  |

### `GPIO_DIR`

- **Offset:** `0x4` | **Reset:** `0xFF` | **Hardening:** `None` | **Write Mask:** `UpperHalf`

GPIO Direction Control (1 = output, 0 = input)

![GPIO_DIR Bitfield](svg/gpio_dir.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `DIR` | `RW` | `READ` | `0xFF` |  |

### `GPIO_IN`

- **Offset:** `0x8` | **Reset:** `0x0` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

Live GPIO Input Pin State

![GPIO_IN Bitfield](svg/gpio_in.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[15:0]` | `PINS` | `RO` | `WRITE` | `0x0` |  |

### `PWM_CFG`

- **Offset:** `0xC` | **Reset:** `0x3FF8000` | **Hardening:** `None` | **Write Mask:** `ByteStrobe`

PWM Period & Duty Cycle

![PWM_CFG Bitfield](svg/pwm_cfg.svg)

| Bits | Field | SW | HW | Reset | Description |
| :--- | :--- | :--- | :--- | :--- | :--- |
| `[31:16]` | `PERIOD` | `RW` | `READ` | `0x3FF` |  |
| `[15:8]` | `DUTY` | `RW` | `READ` | `0x80` |  |
| `[0]` | `ENABLE` | `RW` | `READ` | `0x0` |  |

