.. -----------------------------------------------------------------------------
.. UNCLASSIFIED // FLIGHT INSTRUMENTATION
.. Copyright (c) 2026 RegForge Aerospace Systems. All Rights Reserved.
.. SPDX-License-Identifier: MIT
.. Author: Avionics FPGA & Embedded Team
.. 24-Bit Precision ADC Register Subsystem — Controlled Auto-Generated Output
.. Controlled Interface Control Document (ICD) — Verify Schema Hash
.. File: docs/adc24_ctrl_datasheet.rst | Block: adc24_ctrl v1.0.0 | Schema: 0x905DE9C1
.. -----------------------------------------------------------------------------
====================================
adc24_ctrl Register Reference Manual
====================================

24-Bit Precision Sigma-Delta ADC Controller Demonstrates: - Arbitrary non-power-of-two register width (data_width = 24, byte_width = 3, addr_stride = 4) - Hsiao (30, 24) SECDED + Auto-Scrub (6 check bits mathematically computed for 24-bit words!) - Register number addressing (reg_num = 0, 1, 2) AND automatic sequential offset allocation - Auto-bit-packing syntax: field ENABLE : rw = 1 (1-bit) and field OSR (4) : rw = 4 (4-bit) - Full per-file-type @banner(...) headers & footers stamped across RTL, C++, C99, Python, C#, Formal & Docs!

- **Version**: ``1.0.0``
- **Schema Hash**: ``0x905DE9C1``
- **Geometry**: ``10``-bit addr / ``24``-bit data, ``Little`` endian, ``Lsb0``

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
     - ``CAL_LOCK``
     - ``0x0``
     - None
     - -
     - 3-Byte Lock Register placed by Register Number (#0 -> 0x00)
   * - ``0x4``
     - ``ADC_CTRL``
     - ``0x91``
     - Tmr+Scrub
     - CAL_LOCK
     - Control Register placed by Register Number (#1 -> 0x04) with Auto-Bit-Packing!
   * - ``0x8``
     - ``CAL_OFFSET_24``
     - ``0x123456``
     - SecdedHsiao+Scrub
     - -
     - 24-Bit Hsiao (30,24) SECDED Protected Calibration Offset (Auto-assigned to Reg #2 -> 0x08!)
   * - ``0xC``
     - ``CAL_SCALE_24``
     - ``0x800000``
     - ParityEven
     - -
     - 24-Bit Even-Parity Protected Gain Scale (Auto-assigned to Reg #3 -> 0x0C!)
   * - ``0x10``
     - ``SAMPLE_DATA``
     - ``0x0``
     - None
     - -
     - 24-Bit Live ADC Sample Readback (Auto-assigned to Reg #4 -> 0x10!)
   * - ``0x100``
     - ``RF_MAGIC_ID``
     - ``0x464731``
     - None
     - -
     - RegForge constant identification word ('RFG1' = 0x52464731).
   * - ``0x104``
     - ``RF_SCHEMA_HASH``
     - ``0x5DE9C1``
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
     - ``RF_SCRUB_CTRL``
     - ``0x1``
     - None
     - -
     - ECC (SECDED) & TMR hardware scrubber control and healed-upset counter.

CAL_LOCK (0x0)
^^^^^^^^^^^^^^

.. image:: svg/cal_lock.svg
   :alt: CAL_LOCK bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[23:0]``
     - ``KEY_OR_STATUS``
     - ``RW``
     - ``0x0``
     - Write unlock key sequence (3 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable).

ADC_CTRL (0x4)
^^^^^^^^^^^^^^

.. image:: svg/adc_ctrl.svg
   :alt: ADC_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[8:6]``
     - ``GAIN``
     - ``RW``
     - ``0x2``
     - Programmable gain code (auto-placed at bits [8:6])
   * - ``[5:2]``
     - ``OSR``
     - ``RW``
     - ``0x4``
     - Oversampling ratio exponent (auto-placed at bits [5:2])
   * - ``[1]``
     - ``CONT``
     - ``RW``
     - ``0x0``
     - Continuous conversion mode (auto-placed at bit [1])
   * - ``[0]``
     - ``ENABLE``
     - ``RW``
     - ``0x1``
     - Master ADC enable (auto-placed at bit [0])

CAL_OFFSET_24 (0x8)
^^^^^^^^^^^^^^^^^^^

.. image:: svg/cal_offset_24.svg
   :alt: CAL_OFFSET_24 bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[23:0]``
     - ``TRIM``
     - ``RW``
     - ``0x123456``
     - 24-bit signed offset trim word

CAL_SCALE_24 (0xC)
^^^^^^^^^^^^^^^^^^

.. image:: svg/cal_scale_24.svg
   :alt: CAL_SCALE_24 bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[23:0]``
     - ``SCALE``
     - ``RW``
     - ``0x800000``
     - 24-bit gain multiplier

SAMPLE_DATA (0x10)
^^^^^^^^^^^^^^^^^^

.. image:: svg/sample_data.svg
   :alt: SAMPLE_DATA bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[23:0]``
     - ``CODE``
     - ``RO``
     - ``0x0``
     - Latest 24-bit conversion sample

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
   * - ``[23:0]``
     - ``MAGIC``
     - ``ROCONST``
     - ``0x464731``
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
   * - ``[23:0]``
     - ``HASH``
     - ``ROCONST``
     - ``0x5DE9C1``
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

RF_SCRUB_CTRL (0x110)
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

.. -----------------------------------------------------------------------------
.. Controlled ICD Footer — Release v1.0.0
.. End of RegForge auto-generated artifact — Do not edit manually.
.. UNCLASSIFIED // FLIGHT INSTRUMENTATION
.. -----------------------------------------------------------------------------
