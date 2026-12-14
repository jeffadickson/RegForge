================================
io_hub Register Reference Manual
================================

Multi-Bus Adapter, Hardware FIFO & Burst Memory Window Showcase Demonstrates: - AXI4-Lite -> RISC / OBI Native Bus Adapter + RISC Slave + Wishbone B4 Slave - 4-Wire SPI Mode 0 Slave Register Bridge (@spi_slave) - Off-Chip External SPI Master Device Adapter (@ext_chip) - First-class Hardware FIFO registers (fifo_tx, fifo_rx, fifo_bi) with full/empty SLVERR - Contiguous 16-word Burst Memory Window (WAVE_RAM @ 0x040..0x07C) - CMSIS-SVD, UVM RAL, and Rust #![no_std] ecosystem exports!

- **Version**: ``1.0.0``
- **Schema Hash**: ``0x2078FE33``
- **Geometry**: ``10``-bit addr / ``32``-bit data, ``Little`` endian, ``Lsb0``

Memory Map
----------

.. list-table::
   :header-rows: 1

   * - Offset
     - Register
     - Reset
     - Hardening
     - Lock
     - Description
   * - ``0x0``
     - ``HUB_CTRL``
     - ``0x1``
     - Tmr+Scrub
     - -
     - Control Register (Reg #0 -> 0x00)
   * - ``0x4``
     - ``CMD_FIFO``
     - ``0x0``
     - None
     - -
     - TX-Only Hardware FIFO Register (SW writes push; full returns bus SLVERR!)
   * - ``0x8``
     - ``RESP_FIFO``
     - ``0x0``
     - None
     - -
     - RX-Only Hardware FIFO Register (SW reads pop; empty returns bus SLVERR!)
   * - ``0xC``
     - ``STREAM_FIFO``
     - ``0x0``
     - None
     - -
     - Bidirectional Hardware FIFO Data Port (writes push TX FIFO, reads pop RX FIFO)
   * - ``0x40``
     - ``WAVE_RAM``
     - ``0x0``
     - None
     - -
     - 16-Word (64-Byte) Contiguous Burst Memory Window at 0x040..0x07C
   * - ``0x80``
     - ``PKT_COUNTER``
     - ``0x0``
     - None
     - -
     - Hardware Event Counter (saturating; increments via cnt_pkt_counter_incr_i)
   * - ``0x84``
     - ``HUB_CTRL_ALIAS``
     - ``0x1``
     - Tmr+Scrub
     - -
     - Zero-Flop Register Alias sharing HUB_CTRL storage at offset 0x084
   * - ``0x90``
     - ``AES_KEY_128_W0``
     - ``0x0``
     - None
     - -
     - Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 0: bits [31:0])
   * - ``0x94``
     - ``AES_KEY_128_W1``
     - ``0x0``
     - None
     - -
     - Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 1: bits [63:32])
   * - ``0x98``
     - ``AES_KEY_128_W2``
     - ``0x0``
     - None
     - -
     - Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 2: bits [95:64])
   * - ``0x9C``
     - ``AES_KEY_128_W3``
     - ``0x0``
     - None
     - -
     - Wide 128-Bit AES Key Auto-Split into 4 Consecutive 32-Bit Words (0x090..0x09C) (Wide 128-bit word 3: bits [127:96])
   * - ``0x100``
     - ``RF_MAGIC_ID``
     - ``0x52464731``
     - None
     - -
     - RegForge constant identification word ('RFG1' = 0x52464731).
   * - ``0x104``
     - ``RF_SCHEMA_HASH``
     - ``0x2078FE33``
     - None
     - -
     - Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
   * - ``0x108``
     - ``RF_HEALTH_FLAGS``
     - ``0x0``
     - None
     - -
     - Sticky hardware safety & security fault flags (write 1 to clear).
   * - ``0x10C``
     - ``RF_FAULT_ADDR``
     - ``0x0``
     - None
     - -
     - Address offset of the most recent detected hardening, lock, or decode fault.
   * - ``0x110``
     - ``RF_ERR_COUNTERS``
     - ``0x0``
     - None
     - -
     - Saturating 8-bit SEU & hardening event counters (write any value to clear).
   * - ``0x114``
     - ``RF_SEC_COUNTERS``
     - ``0x0``
     - None
     - -
     - Saturating 8-bit security & bus integrity counters.
   * - ``0x118``
     - ``RF_SCRUB_CTRL``
     - ``0x1``
     - None
     - -
     - ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.

HUB_CTRL (0x0)
^^^^^^^^^^^^^^

.. image:: svg/hub_ctrl.svg
   :alt: HUB_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[2]``
     - ``GO``
     - ``W1P``
     - ``0x0``
     - Trigger waveform DMA burst
   * - ``[1]``
     - ``LOOPBACK``
     - ``RW``
     - ``0x0``
     - Loopback diagnostic mode
   * - ``[0]``
     - ``ENABLE``
     - ``RW``
     - ``0x1``
     - Master enable

CMD_FIFO (0x4)
^^^^^^^^^^^^^^

.. image:: svg/cmd_fifo.svg
   :alt: CMD_FIFO bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``DATA``
     - ``WO``
     - ``0x0``
     - 32-bit command word pushed into TX FIFO

RESP_FIFO (0x8)
^^^^^^^^^^^^^^^

.. image:: svg/resp_fifo.svg
   :alt: RESP_FIFO bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``DATA``
     - ``RO``
     - ``0x0``
     - 32-bit response word popped from RX FIFO

STREAM_FIFO (0xC)
^^^^^^^^^^^^^^^^^

.. image:: svg/stream_fifo.svg
   :alt: STREAM_FIFO bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``DATA``
     - ``RW``
     - ``0x0``
     - Bidirectional FIFO data word

WAVE_RAM (0x40)
^^^^^^^^^^^^^^^

.. image:: svg/wave_ram.svg
   :alt: WAVE_RAM bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``DATA``
     - ``RW``
     - ``0x0``
     - Word element [0..15] inside WAVE_RAM burst memory window.

PKT_COUNTER (0x80)
^^^^^^^^^^^^^^^^^^

.. image:: svg/pkt_counter.svg
   :alt: PKT_COUNTER bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``COUNT``
     - ``RW``
     - ``0x0``
     - 

HUB_CTRL_ALIAS (0x84)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/hub_ctrl_alias.svg
   :alt: HUB_CTRL_ALIAS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[2]``
     - ``GO``
     - ``W1P``
     - ``0x0``
     - Trigger waveform DMA burst
   * - ``[1]``
     - ``LOOPBACK``
     - ``RW``
     - ``0x0``
     - Loopback diagnostic mode
   * - ``[0]``
     - ``ENABLE``
     - ``RW``
     - ``0x1``
     - Master enable

AES_KEY_128_W0 (0x90)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/aes_key_128_w0.svg
   :alt: AES_KEY_128_W0 bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``WORD0``
     - ``RW``
     - ``0x0``
     - Bits [31:0] of 128-bit register AES_KEY_128.

AES_KEY_128_W1 (0x94)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/aes_key_128_w1.svg
   :alt: AES_KEY_128_W1 bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``WORD1``
     - ``RW``
     - ``0x0``
     - Bits [63:32] of 128-bit register AES_KEY_128.

AES_KEY_128_W2 (0x98)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/aes_key_128_w2.svg
   :alt: AES_KEY_128_W2 bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``WORD2``
     - ``RW``
     - ``0x0``
     - Bits [95:64] of 128-bit register AES_KEY_128.

AES_KEY_128_W3 (0x9C)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/aes_key_128_w3.svg
   :alt: AES_KEY_128_W3 bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``WORD3``
     - ``RW``
     - ``0x0``
     - Bits [127:96] of 128-bit register AES_KEY_128.

RF_MAGIC_ID (0x100)
^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_magic_id.svg
   :alt: RF_MAGIC_ID bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``MAGIC``
     - ``ROCONST``
     - ``0x52464731``
     - ASCII 'RFG1' magic identifier.

RF_SCHEMA_HASH (0x104)
^^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_schema_hash.svg
   :alt: RF_SCHEMA_HASH bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``HASH``
     - ``ROCONST``
     - ``0x2078FE33``
     - Compile-time register map fingerprint.

RF_HEALTH_FLAGS (0x108)
^^^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_health_flags.svg
   :alt: RF_HEALTH_FLAGS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[7]``
     - ``BUS_DECODE_ERR``
     - ``W1C``
     - ``0x0``
     - Sticky bus unmapped-address decode error.
   * - ``[6]``
     - ``SHADOW_STG_ERR``
     - ``W1C``
     - ``0x0``
     - Sticky shadowed register storage replica mismatch error.
   * - ``[5]``
     - ``SHADOW_UPD_ERR``
     - ``W1C``
     - ``0x0``
     - Sticky shadowed register dual-write mismatch error.
   * - ``[4]``
     - ``LOCK_VIOLATION``
     - ``W1C``
     - ``0x0``
     - Sticky lock sequence wrong-key or write-while-locked violation.
   * - ``[3]``
     - ``TMR_MISMATCH``
     - ``W1C``
     - ``0x0``
     - Sticky TMR replica voter disagreement detected.
   * - ``[2]``
     - ``SECDED_DBE``
     - ``W1C``
     - ``0x0``
     - Sticky SECDED uncorrectable double-bit error detected.
   * - ``[1]``
     - ``SECDED_SBE``
     - ``W1C``
     - ``0x0``
     - Sticky SECDED single-bit error corrected (and scrubbed if enabled).
   * - ``[0]``
     - ``PARITY_ERR``
     - ``W1C``
     - ``0x0``
     - Sticky parity check mismatch detected on a protected register.

RF_FAULT_ADDR (0x10C)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_fault_addr.svg
   :alt: RF_FAULT_ADDR bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[9:0]``
     - ``ADDR``
     - ``RO``
     - ``0x0``
     - Latched fault register byte offset.

RF_ERR_COUNTERS (0x110)
^^^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_err_counters.svg
   :alt: RF_ERR_COUNTERS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:24]``
     - ``TMR_CNT``
     - ``RO``
     - ``0x0``
     - TMR voter disagreement count.
   * - ``[23:16]``
     - ``SECDED_DBE_CNT``
     - ``RO``
     - ``0x0``
     - SECDED double-bit error detection count.
   * - ``[15:8]``
     - ``SECDED_SBE_CNT``
     - ``RO``
     - ``0x0``
     - SECDED single-bit error correction count.
   * - ``[7:0]``
     - ``PARITY_CNT``
     - ``RO``
     - ``0x0``
     - Parity error count (saturates at 255).

RF_SEC_COUNTERS (0x114)
^^^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_sec_counters.svg
   :alt: RF_SEC_COUNTERS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[23:16]``
     - ``BUS_ERR_CNT``
     - ``RO``
     - ``0x0``
     - Unmapped bus address error count.
   * - ``[15:8]``
     - ``SHADOW_ERR_CNT``
     - ``RO``
     - ``0x0``
     - Shadow register update/storage error count.
   * - ``[7:0]``
     - ``LOCK_ERR_CNT``
     - ``RO``
     - ``0x0``
     - Lock sequence & write-while-locked violation count.

RF_SCRUB_CTRL (0x118)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_scrub_ctrl.svg
   :alt: RF_SCRUB_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:8]``
     - ``SCRUB_CNT``
     - ``RO``
     - ``0x0``
     - Saturating count of SEU upsets healed by hardware ECC/TMR scrubbing.
   * - ``[2]``
     - ``SCRUB_CNT_CLR``
     - ``W1P``
     - ``0x0``
     - Write 1 to clear SCRUB_CNT.
   * - ``[1]``
     - ``SCRUB_FORCE``
     - ``W1P``
     - ``0x0``
     - Write 1 to trigger an immediate 1-cycle scrub sweep across all SECDED & TMR registers.
   * - ``[0]``
     - ``SCRUB_EN``
     - ``RW``
     - ``0x1``
     - Master enable for automatic/periodic ECC & TMR scrubbing.

