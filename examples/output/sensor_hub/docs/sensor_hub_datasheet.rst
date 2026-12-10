====================================
sensor_hub Register Reference Manual
====================================

- **Version**: ``1.0.0``
- **Schema Hash**: ``0x3943EEB6``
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
     - ``CTRL``
     - ``0x4``
     - ParityEven
     - -
     - Main sensor hub control with parity check enabled
   * - ``0x4``
     - ``CAL_COEFF``
     - ``0x10000``
     - SecdedHsiao
     - -
     - SECDED protected calibration factor
   * - ``0x8``
     - ``IRQ_STAT``
     - ``0x0``
     - None
     - -
     - Write-1-to-clear interrupt flags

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
   * - ``[4]``
     - ``TRIG``
     - ``W1P``
     - ``0x0``
     - Trigger single conversion
   * - ``[3:1]``
     - ``OSR``
     - ``RW``
     - ``0x2``
     - Oversampling ratio
   * - ``[0]``
     - ``ENABLE``
     - ``RW``
     - ``0x0``
     - Enable sensor acquisition engine

CAL_COEFF (0x4)
^^^^^^^^^^^^^^^

.. image:: svg/cal_coeff.svg
   :alt: CAL_COEFF bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:0]``
     - ``GAIN``
     - ``RW``
     - ``0x10000``
     - Calibration gain

IRQ_STAT (0x8)
^^^^^^^^^^^^^^

.. image:: svg/irq_stat.svg
   :alt: IRQ_STAT bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[1]``
     - ``OVERFLOW``
     - ``W1C``
     - ``0x0``
     - FIFO overflow interrupt
   * - ``[0]``
     - ``DATA_RDY``
     - ``W1C``
     - ``0x0``
     - Data ready interrupt

