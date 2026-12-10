======================================
minimal_gpio Register Reference Manual
======================================

Minimal Direct-Bus GPIO & PWM Peripheral with Atomic Write-Mask

- **Version**: ``1.0.0``
- **Schema Hash**: ``0xC2D95A5F``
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
     - ``GPIO_OUT``
     - ``0x0``
     - None
     - -
     - Atomic GPIO Output Register (upper 16 bits = write enable mask for lower 16 bits)
   * - ``0x4``
     - ``GPIO_DIR``
     - ``0xFF``
     - None
     - -
     - GPIO Direction Control (1 = output, 0 = input)
   * - ``0x8``
     - ``GPIO_IN``
     - ``0x0``
     - None
     - -
     - Live GPIO Input Pin State
   * - ``0xC``
     - ``PWM_CFG``
     - ``0x3FF8000``
     - None
     - -
     - PWM Period & Duty Cycle

GPIO_OUT (0x0)
^^^^^^^^^^^^^^

.. image:: svg/gpio_out.svg
   :alt: GPIO_OUT bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``PINS``
     - ``RW``
     - ``0x0``
     - 

GPIO_DIR (0x4)
^^^^^^^^^^^^^^

.. image:: svg/gpio_dir.svg
   :alt: GPIO_DIR bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``DIR``
     - ``RW``
     - ``0xFF``
     - 

GPIO_IN (0x8)
^^^^^^^^^^^^^

.. image:: svg/gpio_in.svg
   :alt: GPIO_IN bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[15:0]``
     - ``PINS``
     - ``RO``
     - ``0x0``
     - 

PWM_CFG (0xC)
^^^^^^^^^^^^^

.. image:: svg/pwm_cfg.svg
   :alt: PWM_CFG bitfield layout

.. list-table::
   :header-rows: 1

   * - Bits
     - Field
     - SW
     - Reset
     - Description
   * - ``[31:16]``
     - ``PERIOD``
     - ``RW``
     - ``0x3FF``
     - 
   * - ``[15:8]``
     - ``DUTY``
     - ``RW``
     - ``0x80``
     - 
   * - ``[0]``
     - ``ENABLE``
     - ``RW``
     - ``0x0``
     - 

