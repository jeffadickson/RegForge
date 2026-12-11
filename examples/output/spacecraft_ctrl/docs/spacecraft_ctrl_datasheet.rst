=========================================
spacecraft_ctrl Register Reference Manual
=========================================

Spacecraft Telemetry, Flight Control & Radiation-Hardened Supervisor Block Showcases EVERY flagship RegForge capability: - Multi-step auto-relock & lock-until-reset registers - Triple Modular Redundancy (TMR) with auto-scrubbing - Hsiao (39,32) SECDED with periodic & immediate ECC scrubbing - Even parity protection + Shadowed dual-write protection - Atomic upper-half write-mask register (single-cycle bit set/clear without RMW!) - Multi-clock CDC (MCP handshake, Gray counter, Toggle pulse) across 3 clock domains - Configurable C++20 bit-packing (bitfields + Packed views) - Direct + AXI4-Lite + APB4 + Checked RFGP v1 Debug UART Bridge

- **Version**: ``1.2.0``
- **Schema Hash**: ``0x70267F44``
- **Geometry**: ``12``-bit addr / ``32``-bit data, ``Little`` endian, ``Lsb0``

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
     - ``FLIGHT_LOCK``
     - ``0x0``
     - None
     - -
     - Two-step unlock sequence register (automatically re-locks after each protected write!)
   * - ``0x4``
     - ``BOOT_CFG_LOCK``
     - ``0x1``
     - None
     - -
     - Write-once lock-until-reset register (OpenTitan REGWEN pattern for boot calibration)
   * - ``0x10``
     - ``FLIGHT_CTRL``
     - ``0x8000``
     - Tmr+Scrub
     - FLIGHT_LOCK
     - Triple-Modular-Redundant (TMR) + Auto-Scrub + Lock-Protected Flight Control Register
   * - ``0x14``
     - ``NAV_GAIN``
     - ``0x10000``
     - SecdedHsiao+Scrub
     - FLIGHT_LOCK
     - Hsiao (39,32) SECDED + Auto-Scrub Protected Navigation Proportional Gain
   * - ``0x18``
     - ``ATTITUDE_REF``
     - ``0x40000000``
     - SecdedHsiao+Scrub
     - -
     - Hsiao (39,32) SECDED + Periodic Background Scrubbing Attitude Quaternion Scalar
   * - ``0x1C``
     - ``SENSOR_CFG``
     - ``0x50064``
     - ParityEven
     - BOOT_CFG_LOCK
     - Even-Parity Checked Sensor Configuration (locked until reset by BOOT_CFG_LOCK)
   * - ``0x20``
     - ``PYRO_ARM``
     - ``0x0``
     - Shadow
     - -
     - Shadowed Dual-Write Register (requires 2 identical consecutive writes to arm pyrotechnics)
   * - ``0x24``
     - ``GPIO_ATOMIC``
     - ``0x530``
     - None
     - -
     - Atomic Upper-Half Write-Mask Register: bits [31:16] are single-cycle bit write-enables for [15:0]
   * - ``0x30``
     - ``ADC_CTRL``
     - ``0x2F0``
     - None
     - -
     - Cross-Clock-Domain (CDC) Control Register (bus_clk -> adc_clk via closed-loop MCP handshake)
   * - ``0x34``
     - ``ADC_SAMPLE_CNT``
     - ``0x0``
     - None
     - -
     - Cross-Clock-Domain (CDC) Gray-Code Counter Readback (adc_clk -> bus_clk)
   * - ``0x38``
     - ``RF_TRIGGER``
     - ``0x0``
     - None
     - -
     - Cross-Clock-Domain (CDC) Trigger Pulse (bus_clk -> rf_clk via closed-loop toggle pulse sync)
   * - ``0x3C``
     - ``IRQ_STATUS``
     - ``0x0``
     - None
     - -
     - Sticky Interrupt Status Register (HW sets, SW writes 1 to clear; aggregates into irq_o)
   * - ``0x40``
     - ``CH_0_THRESHOLD``
     - ``0xFE000100``
     - None
     - -
     - Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[0])
   * - ``0x44``
     - ``CH_1_THRESHOLD``
     - ``0xFE000100``
     - None
     - -
     - Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[1])
   * - ``0x48``
     - ``CH_2_THRESHOLD``
     - ``0xFE000100``
     - None
     - -
     - Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[2])
   * - ``0x4C``
     - ``CH_3_THRESHOLD``
     - ``0xFE000100``
     - None
     - -
     - Repeated Register Bank: 4 Identical Channel Thresholds at 0x040..0x04C (Bank CH[3])
   * - ``0x50``
     - ``TELEM_FIFO``
     - ``0x0``
     - None
     - -
     - External Hardware FIFO Window (direct bus pass-through to downstream telemetry FIFO)
   * - ``0x54``
     - ``RF_CMD_MBOX``
     - ``0x0``
     - None
     - -
     - Backpressured Ready/Valid CDC Bus Mailbox (bus_clk -> rf_clk; returns bus error if full)
   * - ``0x60``
     - ``RF_PKT_HDR``
     - ``0x0``
     - None
     - -
     - Staging word 0: Packet header & destination ID
   * - ``0x64``
     - ``RF_PKT_DATA``
     - ``0x0``
     - None
     - -
     - Staging word 1: 32-bit payload data
   * - ``0x68``
     - ``RF_PKT_COMMIT``
     - ``0x0``
     - None
     - -
     - Commit register: Writing this launches all 3 words atomically across CDC!
   * - ``0x100``
     - ``RF_MAGIC_ID``
     - ``0x52464731``
     - None
     - -
     - RegForge constant identification word ('RFG1' = 0x52464731).
   * - ``0x104``
     - ``RF_SCHEMA_HASH``
     - ``0x70267F44``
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

FLIGHT_LOCK (0x0)
^^^^^^^^^^^^^^^^^

.. image:: svg/flight_lock.svg
   :alt: FLIGHT_LOCK bitfield layout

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
     - Write unlock key sequence (2 step(s)). Reads return {step[7:1], unlocked[0]} (keys are never readable).

BOOT_CFG_LOCK (0x4)
^^^^^^^^^^^^^^^^^^^

.. image:: svg/boot_cfg_lock.svg
   :alt: BOOT_CFG_LOCK bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[0]``
     - ``UNLOCKED``
     - ``RW``
     - ``0x1``
     - Write 0 to lock protected registers permanently until hardware reset.

FLIGHT_CTRL (0x10)
^^^^^^^^^^^^^^^^^^

.. image:: svg/flight_ctrl.svg
   :alt: FLIGHT_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:8]``
     - ``PWM_LIM``
     - ``RW``
     - ``0x80``
     - Thruster PWM duty limit
   * - ``[5]``
     - ``SAFE_REQ``
     - ``W1S``
     - ``0x0``
     - Emergency safing latch (write-1-to-set)
   * - ``[4]``
     - ``WDT_KICK``
     - ``W1P``
     - ``0x0``
     - Watchdog kick pulse (1-cycle self-clearing strobe)
   * - ``[3:1]``
     - ``MODE``
     - ``RW``
     - ``0x0``
     - Operating mode selection
   * - ``[0]``
     - ``ENABLE``
     - ``RW``
     - ``0x0``
     - Master enable for attitude control loop

NAV_GAIN (0x14)
^^^^^^^^^^^^^^^

.. image:: svg/nav_gain.svg
   :alt: NAV_GAIN bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``KP``
     - ``RW``
     - ``0x10000``
     - Q16.16 fixed-point proportional control gain

ATTITUDE_REF (0x18)
^^^^^^^^^^^^^^^^^^^

.. image:: svg/attitude_ref.svg
   :alt: ATTITUDE_REF bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``Q0``
     - ``RW``
     - ``0x40000000``
     - Reference attitude setpoint (Q1.30)

SENSOR_CFG (0x1C)
^^^^^^^^^^^^^^^^^

.. image:: svg/sensor_cfg.svg
   :alt: SENSOR_CFG bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[19:17]``
     - ``GAIN_SEL``
     - ``RW``
     - ``0x2``
     - Programmable gain amplifier setting
   * - ``[16]``
     - ``FILTER_EN``
     - ``RW``
     - ``0x1``
     - Enable digital anti-aliasing filter
   * - ``[15:0]``
     - ``SAMPLE_DIV``
     - ``RW``
     - ``0x64``
     - ADC decimation divider

PYRO_ARM (0x20)
^^^^^^^^^^^^^^^

.. image:: svg/pyro_arm.svg
   :alt: PYRO_ARM bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[16]``
     - ``ARM_EN``
     - ``RW``
     - ``0x0``
     - Master pyrotechnic arm enable
   * - ``[15:0]``
     - ``ARM_CODE``
     - ``RW``
     - ``0x0``
     - Pyrotechnic arming signature code

GPIO_ATOMIC (0x24)
^^^^^^^^^^^^^^^^^^

.. image:: svg/gpio_atomic.svg
   :alt: GPIO_ATOMIC bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[11:8]``
     - ``LEDS``
     - ``RW``
     - ``0x5``
     - Telemetry LED indicators
   * - ``[7:4]``
     - ``PWR_RAILS``
     - ``RW``
     - ``0x3``
     - Power rail enables
   * - ``[3:0]``
     - ``HEATERS``
     - ``RW``
     - ``0x0``
     - Heater relay enables (single-write atomic set/clear without RMW!)

ADC_CTRL (0x30)
^^^^^^^^^^^^^^^

.. image:: svg/adc_ctrl.svg
   :alt: ADC_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[11:8]``
     - ``AVG_LOG2``
     - ``RW``
     - ``0x2``
     - Log2 hardware oversampling count
   * - ``[7:4]``
     - ``CH_MASK``
     - ``RW``
     - ``0xF``
     - Channel enable mask
   * - ``[0]``
     - ``START``
     - ``RW``
     - ``0x0``
     - Start ADC acquisition

ADC_SAMPLE_CNT (0x34)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/adc_sample_cnt.svg
   :alt: ADC_SAMPLE_CNT bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``COUNT``
     - ``RO``
     - ``0x0``
     - Monotonic ADC sample counter synchronized via Gray code

RF_TRIGGER (0x38)
^^^^^^^^^^^^^^^^^

.. image:: svg/rf_trigger.svg
   :alt: RF_TRIGGER bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[1]``
     - ``CAL_TRIG``
     - ``W1P``
     - ``0x0``
     - Trigger RF synthesizer recalibration in rf_clk domain
   * - ``[0]``
     - ``TX_START``
     - ``W1P``
     - ``0x0``
     - Initiate RF burst transmission in rf_clk domain

IRQ_STATUS (0x3C)
^^^^^^^^^^^^^^^^^

.. image:: svg/irq_status.svg
   :alt: IRQ_STATUS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[3]``
     - ``OVER_TEMP``
     - ``W1C``
     - ``0x0``
     - 
   * - ``[2]``
     - ``WDT_EXPIRE``
     - ``W1C``
     - ``0x0``
     - 
   * - ``[1]``
     - ``RF_LOCKED``
     - ``W1C``
     - ``0x0``
     - 
   * - ``[0]``
     - ``ADC_DONE``
     - ``W1C``
     - ``0x0``
     - 

CH_0_THRESHOLD (0x40)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch_0_threshold.svg
   :alt: CH_0_THRESHOLD bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:16]``
     - ``HIGH_LIM``
     - ``RW``
     - ``0xFE00``
     - High alarm threshold
   * - ``[15:0]``
     - ``LOW_LIM``
     - ``RW``
     - ``0x100``
     - Low alarm threshold

CH_1_THRESHOLD (0x44)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch_1_threshold.svg
   :alt: CH_1_THRESHOLD bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:16]``
     - ``HIGH_LIM``
     - ``RW``
     - ``0xFE00``
     - High alarm threshold
   * - ``[15:0]``
     - ``LOW_LIM``
     - ``RW``
     - ``0x100``
     - Low alarm threshold

CH_2_THRESHOLD (0x48)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch_2_threshold.svg
   :alt: CH_2_THRESHOLD bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:16]``
     - ``HIGH_LIM``
     - ``RW``
     - ``0xFE00``
     - High alarm threshold
   * - ``[15:0]``
     - ``LOW_LIM``
     - ``RW``
     - ``0x100``
     - Low alarm threshold

CH_3_THRESHOLD (0x4C)
^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/ch_3_threshold.svg
   :alt: CH_3_THRESHOLD bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:16]``
     - ``HIGH_LIM``
     - ``RW``
     - ``0xFE00``
     - High alarm threshold
   * - ``[15:0]``
     - ``LOW_LIM``
     - ``RW``
     - ``0x100``
     - Low alarm threshold

TELEM_FIFO (0x50)
^^^^^^^^^^^^^^^^^

.. image:: svg/telem_fifo.svg
   :alt: TELEM_FIFO bitfield layout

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
     - 32-bit telemetry packet FIFO word

RF_CMD_MBOX (0x54)
^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_cmd_mbox.svg
   :alt: RF_CMD_MBOX bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[23:8]``
     - ``ARG``
     - ``RW``
     - ``0x0``
     - 
   * - ``[7:0]``
     - ``OPCODE``
     - ``RW``
     - ``0x0``
     - RF command opcode & argument delivered coherently with valid/ready backpressure

RF_PKT_HDR (0x60)
^^^^^^^^^^^^^^^^^

.. image:: svg/rf_pkt_hdr.svg
   :alt: RF_PKT_HDR bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:8]``
     - ``LEN``
     - ``RW``
     - ``0x0``
     - 
   * - ``[7:0]``
     - ``DST_ID``
     - ``RW``
     - ``0x0``
     - 

RF_PKT_DATA (0x64)
^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_pkt_data.svg
   :alt: RF_PKT_DATA bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``WORD``
     - ``RW``
     - ``0x0``
     - 

RF_PKT_COMMIT (0x68)
^^^^^^^^^^^^^^^^^^^^

.. image:: svg/rf_pkt_commit.svg
   :alt: RF_PKT_COMMIT bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``LAUNCH_TAG``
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
     - ``0x70267F44``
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
   * - ``[11:0]``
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

