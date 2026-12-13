# Physical conversion

## Negative slopes

For raw code x, the physical reading is x times scale plus offset. Evaluate both raw endpoints and put the smaller physical value first. For the unsigned eight-bit REVERSE field, scale is −1 V per code and offset is 255 V. Code 55 reads 200 V. Encoding 200 V gives 55. Values below 0 V saturate at code 255 and values above 255 V saturate at code 0.

## Integer boundaries

Clamp the physical input to its declared interval, invert the linear mapping, round ties away from zero and saturate the result before packing. A signed field uses two’s complement. A 64-bit unsigned code must never pass through a signed 64-bit conversion. For example, the exact code 9223372036854775808 must survive a round trip at unit scale.

Binary64 has 53 significant bits. It cannot distinguish every adjacent 64-bit integer. Even the maximum unsigned code converts to a floating value of 2 raised to 64. At that endpoint the encoder returns all ones. Use the raw register interface for exact arbitrary bit patterns. A field's physical range must be finite. Pass only finite values to the native conversion APIs. The C# and Python clients reject nonfinite physical input.

## Calibration tables

A raw-sorted lookup table can rise or fall. The inverse requires a strictly monotonic sequence. A physical value exactly on a knot returns the stored code. Between knots the conversion interpolates linearly. Near the high end of a wide raw axis, the precision of intermediate results is still limited by binary64.

## Common corpus

At an exact raw key, read the stored value before converting units. Interpolate only between keys. For example, the KNOT fixture starts at −2⁵³ and stores 1 at raw code 1. Interpolating all the way to that key loses the 1 in binary64 subtraction and returns zero. The next two test rows check the midpoint of the following segment and its endpoint.

Each row of `tests/conformance/vectors.txt` contains register, physical input, expected raw code and expected decoded value. Both directions are compared independently. The 30 cases use exact binary64 expectations and no tolerance. C99 and C++20 also run with undefined-behavior and floating-cast-overflow sanitizers. This corpus covers field APIs, not transport timing, display formatting or all possible unit conversions.
