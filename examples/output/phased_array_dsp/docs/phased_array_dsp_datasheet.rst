.. -----------------------------------------------------------------------------
.. CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
.. Copyright (c) 2026 RegForge + Cameo-script Phased-Array Systems
.. SPDX-License-Identifier: MIT
.. Author: RF FPGA Architecture Team
.. Generated from Cameo 1.0 (Cameo-script) + SharpUnits ISO 80000
.. File: docs/phased_array_dsp_datasheet.rst | Block: phased_array_dsp v1.0.0 | Schema: 0xF0BA1CA9
.. -----------------------------------------------------------------------------
==========================================
phased_array_dsp Register Reference Manual
==========================================

Programmatic Cameo 1.0 Phased-Array Radar Beamformer CSR Block

- **Version**: ``1.0.0``
- **Schema Hash**: ``0xF0BA1CA9``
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
     - ``RF_TX_LOCK``
     - ``0x0``
     - None
     - -
     - RF transmit safety interlock
   * - ``0x4``
     - ``ARRAY_CTRL``
     - ``0x0``
     - Tmr+Scrub
     - RF_TX_LOCK
     - Master beamformer mode & TX enable
   * - ``0x8``
     - ``TR_POWER``
     - ``0xF``
     - None
     - -
     - Atomic T/R module rail enables
   * - ``0xC``
     - ``DAC_CTRL``
     - ``0x0``
     - None
     - -
     - Calibrated Unipolar Bias & Bipolar Steering DACs
   * - ``0x10``
     - ``TEMP_SNS``
     - ``0x800``
     - None
     - -
     - Non-linear NTC PA Thermistor Calibration Register
   * - ``0x20``
     - ``CH0_PHASE_GAIN``
     - ``0x0``
     - SecdedHsiao+Scrub
     - -
     - Element phase shifter & attenuator (CH[0])
   * - ``0x24``
     - ``CH0_RSSI``
     - ``0x0``
     - None
     - -
     - Element live RSSI detector (CH[0])
   * - ``0x30``
     - ``CH1_PHASE_GAIN``
     - ``0x0``
     - SecdedHsiao+Scrub
     - -
     - Element phase shifter & attenuator (CH[1])
   * - ``0x34``
     - ``CH1_RSSI``
     - ``0x0``
     - None
     - -
     - Element live RSSI detector (CH[1])
   * - ``0x40``
     - ``CH2_PHASE_GAIN``
     - ``0x0``
     - SecdedHsiao+Scrub
     - -
     - Element phase shifter & attenuator (CH[2])
   * - ``0x44``
     - ``CH2_RSSI``
     - ``0x0``
     - None
     - -
     - Element live RSSI detector (CH[2])
   * - ``0x50``
     - ``CH3_PHASE_GAIN``
     - ``0x0``
     - SecdedHsiao+Scrub
     - -
     - Element phase shifter & attenuator (CH[3])
   * - ``0x54``
     - ``CH3_RSSI``
     - ``0x0``
     - None
     - -
     - Element live RSSI detector (CH[3])
   * - ``0x80``
     - ``BEAM_WEIGHT_LUT``
     - ``0x0``
     - None
     - -
     - 16-word complex beam-steering weight table
   * - ``0x100``
     - ``RF_MAGIC_ID``
     - ``0x52464731``
     - None
     - -
     - RegForge constant identification word ('RFG1' = 0x52464731).
   * - ``0x104``
     - ``RF_SCHEMA_HASH``
     - ``0xF0BA1CA9``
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

RF_TX_LOCK (0x0)
^^^^^^^^^^^^^^^^

.. image:: svg/rf_tx_lock.svg
   :alt: RF_TX_LOCK bitfield layout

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
     - Write unlock key sequence (3 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable).

ARRAY_CTRL (0x4)
^^^^^^^^^^^^^^^^

.. image:: svg/array_ctrl.svg
   :alt: ARRAY_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[4]``
     - ``SYNC_TRIG``
     - ``W1P``
     - ``0x0``
     - Trigger coherent phase latch
   * - ``[3:1]``
     - ``MODE``
     - ``RW``
     - ``0x0``
     - Beamformer operating mode
   * - ``[0]``
     - ``TX_EN``
     - ``RW``
     - ``0x0``
     - Master RF PA transmit enable

TR_POWER (0x8)
^^^^^^^^^^^^^^

.. image:: svg/tr_power.svg
   :alt: TR_POWER bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[7:4]``
     - ``PA_EN``
     - ``RW``
     - ``0x0``
     - Power amplifier enables
   * - ``[3:0]``
     - ``LNA_EN``
     - ``RW``
     - ``0xF``
     - Low-noise amplifier enables

DAC_CTRL (0xC)
^^^^^^^^^^^^^^

.. image:: svg/dac_ctrl.svg
   :alt: DAC_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:16]``
     - ``VSTEER``
     - ``RW``
     - ``0x0``
     - 16-bit bipolar two's-complement steering DAC (-10V..+10V)
   * - ``[11:0]``
     - ``VBIAS``
     - ``RW``
     - ``0x0``
     - 12-bit unipolar bias DAC (0.0V..3.3V)

TEMP_SNS (0x10)
^^^^^^^^^^^^^^^

.. image:: svg/temp_sns.svg
   :alt: TEMP_SNS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[11:0]``
     - ``PA_TEMP``
     - ``RW``
     - ``0x800``
     - Non-linear NTC thermistor curve (-40..125 C)

CH0_PHASE_GAIN (0x20)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch0_phase_gain.svg
   :alt: CH0_PHASE_GAIN bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[20]``
     - ``ACTIVE``
     - ``RW``
     - ``0x0``
     - Element active flag
   * - ``[19:12]``
     - ``ATTEN_DB``
     - ``RW``
     - ``0x0``
     - Digital step attenuator (0.5 dB LSB)
   * - ``[11:0]``
     - ``PHASE_DEG``
     - ``RW``
     - ``0x0``
     - Phase shift (0.1 deg LSB)

CH0_RSSI (0x24)
^^^^^^^^^^^^^^^

.. image:: svg/ch0_rssi.svg
   :alt: CH0_RSSI bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``RSSI_RAW``
     - ``RO``
     - ``0x0``
     - Measured RF power

CH1_PHASE_GAIN (0x30)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch1_phase_gain.svg
   :alt: CH1_PHASE_GAIN bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[20]``
     - ``ACTIVE``
     - ``RW``
     - ``0x0``
     - Element active flag
   * - ``[19:12]``
     - ``ATTEN_DB``
     - ``RW``
     - ``0x0``
     - Digital step attenuator (0.5 dB LSB)
   * - ``[11:0]``
     - ``PHASE_DEG``
     - ``RW``
     - ``0x0``
     - Phase shift (0.1 deg LSB)

CH1_RSSI (0x34)
^^^^^^^^^^^^^^^

.. image:: svg/ch1_rssi.svg
   :alt: CH1_RSSI bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``RSSI_RAW``
     - ``RO``
     - ``0x0``
     - Measured RF power

CH2_PHASE_GAIN (0x40)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch2_phase_gain.svg
   :alt: CH2_PHASE_GAIN bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[20]``
     - ``ACTIVE``
     - ``RW``
     - ``0x0``
     - Element active flag
   * - ``[19:12]``
     - ``ATTEN_DB``
     - ``RW``
     - ``0x0``
     - Digital step attenuator (0.5 dB LSB)
   * - ``[11:0]``
     - ``PHASE_DEG``
     - ``RW``
     - ``0x0``
     - Phase shift (0.1 deg LSB)

CH2_RSSI (0x44)
^^^^^^^^^^^^^^^

.. image:: svg/ch2_rssi.svg
   :alt: CH2_RSSI bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``RSSI_RAW``
     - ``RO``
     - ``0x0``
     - Measured RF power

CH3_PHASE_GAIN (0x50)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch3_phase_gain.svg
   :alt: CH3_PHASE_GAIN bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[20]``
     - ``ACTIVE``
     - ``RW``
     - ``0x0``
     - Element active flag
   * - ``[19:12]``
     - ``ATTEN_DB``
     - ``RW``
     - ``0x0``
     - Digital step attenuator (0.5 dB LSB)
   * - ``[11:0]``
     - ``PHASE_DEG``
     - ``RW``
     - ``0x0``
     - Phase shift (0.1 deg LSB)

CH3_RSSI (0x54)
^^^^^^^^^^^^^^^

.. image:: svg/ch3_rssi.svg
   :alt: CH3_RSSI bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``RSSI_RAW``
     - ``RO``
     - ``0x0``
     - Measured RF power

BEAM_WEIGHT_LUT (0x80)
^^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/beam_weight_lut.svg
   :alt: BEAM_WEIGHT_LUT bitfield layout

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
     - ``0xF0BA1CA9``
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

.. -----------------------------------------------------------------------------
.. Verify Schema Hash Against FPGA Bitstream
.. CONTROLLED ICD // CAMEO 1.0 HERMETIC SPEC
.. -----------------------------------------------------------------------------
