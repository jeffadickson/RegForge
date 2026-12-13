// RF-PROOF-ADDRESS. Use a subtraction guard before computing the end on a machine word.
module RegisterMath {
  function Fits(start: nat, size: nat, limit: nat): bool
    ensures Fits(start, size, limit) <==> 0 < size && start + size <= limit
  {
    start < limit && 0 < size && size <= limit - start
  }

  // The C# checker widens both the product and the sum to UInt128.
  lemma EndFits(start: nat, stride: nat, depth: nat)
    requires start < 0x10000000000000000 && stride < 0x10000000000000000
    requires depth <= 0x7fffffff
    ensures start + stride * depth < 0x100000000000000000000000000000000
  {
    assert stride * depth <= stride * 0x7fffffff;
  }

  // Half-open, ordered intervals. Equality at the boundary is legal.
  lemma Disjoint(a: nat, n: nat, b: nat, m: nat, limit: nat, x: nat)
    requires Fits(a, n, limit) && Fits(b, m, limit)
    requires a + n <= b
    requires a <= x < a + n
    ensures x < limit && !(b <= x < b + m)
  {}

  // RF-PROOF-ROUND. Exact integer arithmetic on a fixed-point numerator.
  function Magnitude(n: int, scale: int): int
    requires scale > 0 && n >= 0
    ensures 2 * n + scale == Magnitude(n, scale) * (2 * scale) + (2 * n + scale) % (2 * scale)
    ensures 0 <= (2 * n + scale) % (2 * scale) < 2 * scale
  {
    (2 * n + scale) / (2 * scale)
  }

  function Round(n: int, scale: int): int
    requires scale > 0
    ensures n < 0 ==> -scale < 2*n - Round(n,scale)*(2*scale) <= scale
    ensures n >= 0 ==> -scale <= 2*n - Round(n,scale)*(2*scale) < scale
  {
    if n < 0 then -Magnitude(-n,scale) else Magnitude(n,scale)
  }

  function Encode(n: int, scale: int, lo: int, hi: int): int
    requires scale > 0 && lo <= hi
    ensures lo <= Encode(n,scale,lo,hi) <= hi
    ensures Round(n,scale) <= lo ==> Encode(n,scale,lo,hi) == lo
    ensures Round(n,scale) >= hi ==> Encode(n,scale,lo,hi) == hi
    ensures lo < Round(n,scale) < hi ==> Encode(n,scale,lo,hi) == Round(n,scale)
  {
    var q := Round(n,scale);
    if q < lo then lo else if q > hi then hi else q
  }

  // RF-PACK-SEARCH. An undo must restore all prior payload and reserved bits.
  function Undo(used: bv64, added: bv64): bv64
    requires (used & added) == 0
    ensures Undo(used, added) == used
  {
    (used | added) ^ added
  }

  // Equivalent occupancies admit exactly the same next bit masks.
  lemma EquivalentWords(left: bv64, right: bv64, field: bv64)
    requires left == right
    ensures ((left & field) == 0) <==> ((right & field) == 0)
    ensures (left | field) == (right | field)
  {}

  // Any candidate below the ceiling bound lacks capacity.
  lemma Insufficient(bits: nat, capacity: nat, words: nat)
    requires capacity > 0
    requires words < (bits + capacity - 1) / capacity
    ensures words * capacity < bits
  {
    var n := bits + capacity - 1;
    assert (words + 1) * capacity <= (n / capacity) * capacity;
    assert n == (n / capacity) * capacity + n % capacity;
  }

  method Main() {
    print Fits(252, 4, 256), " ", Fits(18446744073709551612, 8, 256), "\n";
    // Supply independent, exact quarter-step results to the .NET runner.
    var i: int := -520;
    while i <= 520
      decreases 521 - i
    {
      print i, " ", Encode(i, 4, -128, 127), "\n";
      i := i + 1;
    }
  }
}
