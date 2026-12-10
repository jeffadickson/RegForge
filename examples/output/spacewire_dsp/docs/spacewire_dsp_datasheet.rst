=======================================
spacewire_dsp Register Reference Manual
=======================================

Big-Endian + MSB0 Bit-Order SpaceWire / PowerPC DSP Interface Demonstrates independent endianness control: - Logical register endian = big, physical AXI/Direct bus endian = little -> automatic wire byte-lane swapping & WSTRB reversal! - MSB0 bit numbering (bit 0 = MSB, bit 31 = LSB) matching aerospace SpaceWire/MIL-STD ICDs!

- **Version**: ``2.0.0``
- **Schema Hash**: ``0x3FD47C99``
- **Geometry**: ``10``-bit addr / ``32``-bit data, ``Big`` endian, ``Msb0``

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
     - ``LINK_LOCK``
     - ``0x0``
     - None
     - -
     - SpaceWire Link Control (MSB0: bit 0 is physical bit 31!)
   * - ``0x4``
     - ``LINK_CTRL``
     - ``0x400A1234``
     - ParityOdd
     - LINK_LOCK
     - 
   * - ``0x8``
     - ``ROUTE_KEY``
     - ``0xABCD0102``
     - SecdedHsiao+Scrub
     - -
     - Hsiao SECDED Protected SpaceWire Logical Routing Key
   * - ``0xC``
     - ``LINK_STATUS``
     - ``0x0``
     - None
     - -
     - Link Status Register
   * - ``0x100``
     - ``RF_MAGIC_ID``
     - ``0x52464731``
     - None
     - -
     - RegForge constant identification word ('RFG1' = 0x52464731).
   * - ``0x104``
     - ``RF_SCHEMA_HASH``
     - ``0x3FD47C99``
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

LINK_LOCK (0x0)
^^^^^^^^^^^^^^^

.. image:: svg/link_lock.svg
   :alt: LINK_LOCK bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``KEY_OR_STATUS``
     - ``RW``
     - ``0x0``
     - Write unlock key sequence (1 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable).

LINK_CTRL (0x4)
^^^^^^^^^^^^^^^

.. image:: svg/link_ctrl.svg
   :alt: LINK_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[0]``
     - ``LINK_START``
     - ``RW``
     - ``0x0``
     - Link start (MSB0 bit 0 -> physical bit 31)
   * - ``[1]``
     - ``AUTO_START``
     - ``RW``
     - ``0x1``
     - Autostart enable (MSB0 bit 1 -> physical bit 30)
   * - ``[2]``
     - ``LINK_DIS``
     - ``RW``
     - ``0x0``
     - Link disable (MSB0 bit 2 -> physical bit 29)
   * - ``[8:15]``
     - ``TX_DIV``
     - ``RW``
     - ``0xA``
     - TX clock divisor (MSB0 bits 8..15 -> physical bits 23..16)
   * - ``[16:31]``
     - ``PKT_TAG``
     - ``RW``
     - ``0x1234``
     - Packet sequence tag (MSB0 bits 16..31 -> physical bits 15..0)

ROUTE_KEY (0x8)
^^^^^^^^^^^^^^^

.. image:: svg/route_key.svg
   :alt: ROUTE_KEY bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[0:31]``
     - ``KEY_WORD``
     - ``RW``
     - ``0xABCD0102``
     - 

LINK_STATUS (0xC)
^^^^^^^^^^^^^^^^^

.. image:: svg/link_status.svg
   :alt: LINK_STATUS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[0:3]``
     - ``STATE``
     - ``RO``
     - ``0x0``
     - 
   * - ``[4]``
     - ``RX_ERR``
     - ``W1C``
     - ``0x0``
     - 
   * - ``[24:31]``
     - ``TX_CRED``
     - ``RO``
     - ``0x0``
     - 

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
     - ``0x3FD47C99``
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

