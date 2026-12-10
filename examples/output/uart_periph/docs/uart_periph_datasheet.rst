=====================================
uart_periph Register Reference Manual
=====================================

Simple UART controller register map defined in YAML

- **Version**: ``1.0.0``
- **Schema Hash**: ``0xA45B368B``
- **Geometry**: ``8``-bit addr / ``32``-bit data, ``Little`` endian, ``Lsb0``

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
     - ``CTRL``
     - ``0x3``
     - Tmr+Scrub
     - -
     - UART control register (TMR hardened)
   * - ``0x4``
     - ``BAUD_DIV``
     - ``0x1B2``
     - ParityEven
     - -
     - Baud rate clock divisor
   * - ``0x8``
     - ``STATUS``
     - ``0x0``
     - None
     - -
     - Live UART status flags
   * - ``0x20``
     - ``RF_MAGIC_ID``
     - ``0x52464731``
     - None
     - -
     - RegForge constant identification word ('RFG1' = 0x52464731).
   * - ``0x24``
     - ``RF_SCHEMA_HASH``
     - ``0xA45B368B``
     - None
     - -
     - Deterministic CRC-32 schema hash matching .regmap.json and UART RFGP PING.
   * - ``0x28``
     - ``RF_HEALTH_FLAGS``
     - ``0x0``
     - None
     - -
     - Sticky hardware safety & security fault flags (write 1 to clear).
   * - ``0x2C``
     - ``RF_FAULT_ADDR``
     - ``0x0``
     - None
     - -
     - Address offset of the most recent detected hardening, lock, or decode fault.
   * - ``0x30``
     - ``RF_ERR_COUNTERS``
     - ``0x0``
     - None
     - -
     - Saturating 8-bit SEU & hardening event counters (write any value to clear).
   * - ``0x34``
     - ``RF_SEC_COUNTERS``
     - ``0x0``
     - None
     - -
     - Saturating 8-bit security & bus integrity counters.
   * - ``0x38``
     - ``RF_SCRUB_CTRL``
     - ``0x1``
     - None
     - -
     - ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.

CTRL (0x0)
^^^^^^^^^^

.. image:: svg/ctrl.svg
   :alt: CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[3:2]``
     - ``PARITY_MODE``
     - ``RW``
     - ``0x0``
     - 0=none, 1=even, 2=odd
   * - ``[1]``
     - ``RX_EN``
     - ``RW``
     - ``0x1``
     - Enable UART receiver
   * - ``[0]``
     - ``TX_EN``
     - ``RW``
     - ``0x1``
     - Enable UART transmitter

BAUD_DIV (0x4)
^^^^^^^^^^^^^^

.. image:: svg/baud_div.svg
   :alt: BAUD_DIV bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``DIV``
     - ``RW``
     - ``0x1B2``
     - Clock divider (50 MHz / 115200)

STATUS (0x8)
^^^^^^^^^^^^

.. image:: svg/status.svg
   :alt: STATUS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[2]``
     - ``FRAME_ERR``
     - ``W1C``
     - ``0x0``
     - Framing error sticky flag
   * - ``[1]``
     - ``RX_VALID``
     - ``RO``
     - ``0x0``
     - RX byte available
   * - ``[0]``
     - ``TX_FULL``
     - ``RO``
     - ``0x0``
     - TX FIFO full

RF_MAGIC_ID (0x20)
^^^^^^^^^^^^^^^^^^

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

RF_SCHEMA_HASH (0x24)
^^^^^^^^^^^^^^^^^^^^^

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
     - ``0xA45B368B``
     - Compile-time register map fingerprint.

RF_HEALTH_FLAGS (0x28)
^^^^^^^^^^^^^^^^^^^^^^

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

RF_FAULT_ADDR (0x2C)
^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_fault_addr.svg
   :alt: RF_FAULT_ADDR bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[7:0]``
     - ``ADDR``
     - ``RO``
     - ``0x0``
     - Latched fault register byte offset.

RF_ERR_COUNTERS (0x30)
^^^^^^^^^^^^^^^^^^^^^^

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

RF_SEC_COUNTERS (0x34)
^^^^^^^^^^^^^^^^^^^^^^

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

RF_SCRUB_CTRL (0x38)
^^^^^^^^^^^^^^^^^^^^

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

