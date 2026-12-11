=======================================
watchdog_ctrl Register Reference Manual
=======================================

Safety-Critical Watchdog Timer Controller with 3-Byte Timed Sequence Lock Demonstrates: - 3-byte configurable unlock sequence (key_bytes = [0xA5, 0x5A, 0xC3]) - Configurable sequence-completion window (seq_timeout_cycles / seq_timeout_ms) - Configurable unlocked window (unlock_timeout_cycles / unlock_timeout_s, up to 60s+) - Immediate auto-relock after writing the protected WDT register - Every-cycle self-refreshing TMR on WDT_CTRL + Hsiao SECDED + Scrub on WDT_PERIOD

- **Version**: ``1.0.0``
- **Schema Hash**: ``0x8C864F37``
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
     - ``WDT_LOCK``
     - ``0x0``
     - None
     - -
     - 3-Byte Timed Sequence Lock protecting Watchdog Control: Write 0xA5 -> 0x5A -> 0xC3 within seq_timeout_cycles to unlock; auto-relocks immediately after writing WDT_CTRL OR if unlock_timeout_cycles expires! (Use seq_timeout_ms / unlock_timeout_s = 60.0 for real 1-minute hardware windows, or override LK_WDT_LOCK_SEQ_TIMEOUT / LK_WDT_LOCK_UNLOCK_TIMEOUT Verilog parameters.)
   * - ``0x4``
     - ``WDT_PRESCALE_LOCK``
     - ``0x0``
     - None
     - -
     - Production-Scale 60-Second (1-Minute) 3-Byte Timed Lock for Watchdog Prescaler
   * - ``0x10``
     - ``WDT_CTRL``
     - ``0xB``
     - Tmr+Scrub
     - WDT_LOCK
     - Every-Cycle Self-Refreshing TMR Watchdog Control Register (3-byte timed sequence protected!)
   * - ``0x14``
     - ``WDT_KICK``
     - ``0x0``
     - None
     - -
     - Watchdog Kick / Pet Register (single-cycle pulse; no lock required for routine kicks)
   * - ``0x18``
     - ``WDT_PERIOD``
     - ``0x2FAF080``
     - SecdedHsiao+Scrub
     - WDT_PRESCALE_LOCK
     - Hsiao SECDED + Auto-Scrub Watchdog Timeout Reload Value (60s-window 3-byte lock protected)
   * - ``0x1C``
     - ``WDT_STATUS``
     - ``0x4``
     - None
     - -
     - Watchdog Status & Early-Warning Interrupt Register
   * - ``0x100``
     - ``RF_MAGIC_ID``
     - ``0x52464731``
     - None
     - -
     - RegForge constant identification word ('RFG1' = 0x52464731).
   * - ``0x104``
     - ``RF_SCHEMA_HASH``
     - ``0x8C864F37``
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

WDT_LOCK (0x0)
^^^^^^^^^^^^^^

.. image:: svg/wdt_lock.svg
   :alt: WDT_LOCK bitfield layout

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

WDT_PRESCALE_LOCK (0x4)
^^^^^^^^^^^^^^^^^^^^^^^

.. image:: svg/wdt_prescale_lock.svg
   :alt: WDT_PRESCALE_LOCK bitfield layout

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

WDT_CTRL (0x10)
^^^^^^^^^^^^^^^

.. image:: svg/wdt_ctrl.svg
   :alt: WDT_CTRL bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[3]``
     - ``FREEZE_DIS``
     - ``RW``
     - ``0x1``
     - Debug halt freeze inhibit
   * - ``[2]``
     - ``WINDOW_EN``
     - ``RW``
     - ``0x0``
     - Windowed watchdog mode enable
   * - ``[1]``
     - ``RESET_EN``
     - ``RW``
     - ``0x1``
     - Reset system on timeout (1 = hard reset, 0 = IRQ only)
   * - ``[0]``
     - ``ENABLE``
     - ``RW``
     - ``0x1``
     - Watchdog master enable (1 = armed)

WDT_KICK (0x14)
^^^^^^^^^^^^^^^

.. image:: svg/wdt_kick.svg
   :alt: WDT_KICK bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[0]``
     - ``KICK``
     - ``W1P``
     - ``0x0``
     - Write 1 to pet/refresh the watchdog timer

WDT_PERIOD (0x18)
^^^^^^^^^^^^^^^^^

.. image:: svg/wdt_period.svg
   :alt: WDT_PERIOD bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``TICKS``
     - ``RW``
     - ``0x2FAF080``
     - Watchdog expiration count in bus_clk ticks

WDT_STATUS (0x1C)
^^^^^^^^^^^^^^^^^

.. image:: svg/wdt_status.svg
   :alt: WDT_STATUS bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[2]``
     - ``ACTIVE``
     - ``RO``
     - ``0x1``
     - Watchdog currently active
   * - ``[1]``
     - ``RESET_FLAG``
     - ``W1C``
     - ``0x0``
     - Last reset was caused by watchdog timeout (W1C)
   * - ``[0]``
     - ``WARN_IRQ``
     - ``W1C``
     - ``0x0``
     - Watchdog early-warning interrupt flag (W1C)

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
     - ``0x8C864F37``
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

