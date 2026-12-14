// G87 and G88. Local pruning and group facts for the register allocation search.
module Allocation {
  // A feasible suffix over anonymous words can be renamed. Swapping equal masks
  // preserves ALL pairwise conflicts, not merely the first placement.
  function Flip(i: nat, a: nat, b: nat): nat {
    if i == a then b else if i == b then a else i
  }
  lemma Permutation(i: nat, j: nat, a: nat, b: nat)
    ensures Flip(Flip(i,a,b),a,b) == i
    ensures (Flip(i,a,b) == Flip(j,a,b)) <==> i == j
  {}
  lemma SameOccupancy(used: seq<bv64>, i: nat, a: nat, b: nat, m: bv64)
    requires a < |used| && b < |used| && i < |used| && used[a] == used[b]
    ensures Flip(i,a,b) < |used|
    ensures (used[Flip(i,a,b)] & m) == (used[i] & m)
  {}

  // Search undo after finalizing an exclusive group must recover the prior bits.
  lemma Exclusive(used: bv64)
    ensures (used | (!used)) == 0xffffffffffffffff
    ensures ((used | (!used)) ^ (!used)) == used
  {}

  // With non-overlap and increasing order, contiguity is equivalent to touching
  // neighbors. Apply this step successively to a contiguous prefix.
  lemma Adjacent(start: nat, width: nat, next: nat, count: nat)
    requires start + width <= next && count > 0
    ensures (next + count - start == width + count) <==> (start + width == next)
  {}

  // Extending an occupied-word set can only add a preferred split. Charge
  // exactly once, when the second distinct word first appears.
  function Charge(words: set<nat>): nat { if |words| > 1 then 1 else 0 }
  lemma Split(words: set<nat>, w: nat)
    ensures Charge(words + {w}) == Charge(words) + (if |words| == 1 && w !in words then 1 else 0)
  {
    if w in words { assert words + {w} == words; }
    else { assert |words + {w}| == |words| + 1; }
  }

  // An ascending, exhaustive sequence of feasible-bound tests must stop at the
  // least feasible word count. A false entry denotes a complete failed search.
  function First(feasible: seq<bool>): nat
    ensures First(feasible) <= |feasible|
    ensures First(feasible) < |feasible| ==> feasible[First(feasible)]
    ensures forall i :: 0 <= i < First(feasible) ==> !feasible[i]
    decreases |feasible|
  {
    if |feasible| == 0 || feasible[0] then 0 else 1 + First(feasible[1..])
  }

  // Every complete hard group, including an ungrouped singleton, is one
  // transition of this model. Its mask is a prevalidated local placement.
  // No pins, per-word reservations, or history-dependent preferences here.
  datatype Step = Place(word: nat, bits: bv64, exclusive: bool)
  function Next(used: seq<bv64>, p: Step): seq<bv64>
    requires p.word < |used|
  {
    used[p.word := if p.exclusive then 0xffffffffffffffff else used[p.word] | p.bits]
  }
  predicate Legal(used: seq<bv64>, plan: seq<Step>)
    decreases |plan|
  {
    |plan| == 0 ||
    (plan[0].word < |used| &&
     (used[plan[0].word] & plan[0].bits) == 0 &&
     (!plan[0].exclusive || used[plan[0].word] == 0) &&
     Legal(Next(used,plan[0]),plan[1..]))
  }
  function Rename(plan: seq<Step>, a: nat, b: nat): seq<Step>
    decreases |plan|
  {
    if |plan| == 0 then [] else
      [Place(Flip(plan[0].word,a,b),plan[0].bits,plan[0].exclusive)] + Rename(plan[1..],a,b)
  }
  predicate Renamed(left: seq<bv64>, right: seq<bv64>, a: nat, b: nat)
  {
    |left| == |right| && a < |left| && b < |left| &&
    (forall i :: 0 <= i < |left| ==> Flip(i,a,b) < |right| && left[i] == right[Flip(i,a,b)])
  }

  // Any legal continuation at a depth with identical residual groups can
  // be replayed after swapping word names. No limit on plan length.
  lemma Replay(left: seq<bv64>, right: seq<bv64>, plan: seq<Step>, a: nat, b: nat)
    requires Renamed(left,right,a,b) && Legal(left,plan)
    ensures Legal(right,Rename(plan,a,b))
    decreases |plan|
  {
    if |plan| != 0 {
      var p := plan[0];
      var q := Place(Flip(p.word,a,b),p.bits,p.exclusive);
      assert left[p.word] == right[q.word];
      var x := Next(left,p);
      var y := Next(right,q);
      forall i | 0 <= i < |x|
        ensures Flip(i,a,b) < |y| && x[i] == y[Flip(i,a,b)]
      {
        Permutation(i,p.word,a,b);
      }
      assert Renamed(x,y,a,b);
      Replay(x,y,plan[1..],a,b);
      assert Rename(plan,a,b)[1..] == Rename(plan[1..],a,b);
    }
  }

  lemma PruneEqual(used: seq<bv64>, plan: seq<Step>, w: nat)
    requires |plan| > 0 && Legal(used,plan)
    requires w < |used| && used[w] == used[plan[0].word]
    ensures Legal(used,Rename(plan,plan[0].word,w))
    ensures Rename(plan,plan[0].word,w)[0].word == w
  {
    assert Renamed(used,used,plan[0].word,w);
    Replay(used,used,plan,plan[0].word,w);
  }

  // The preferred budget is charged once per split group regardless of
  // member order, size or how often an already split group changes word.
  function Increment(words: set<nat>, suffix: seq<nat>): nat
    decreases |suffix|
  {
    if |suffix| == 0 then 0 else
      (if |words| == 1 && suffix[0] !in words then 1 else 0) +
      Increment(words + {suffix[0]},suffix[1..])
  }
  function Members(words: set<nat>, suffix: seq<nat>): set<nat>
    decreases |suffix|
  {
    if |suffix| == 0 then words else Members(words + {suffix[0]},suffix[1..])
  }
  lemma Budget(words: set<nat>, suffix: seq<nat>)
    ensures Charge(words) + Increment(words,suffix) == Charge(Members(words,suffix))
    decreases |suffix|
  {
    if |suffix| > 0 {
      Split(words,suffix[0]);
      Budget(words + {suffix[0]},suffix[1..]);
    }
  }

  // Compile a reference table with the same function used by the lemma.
  method Main() {
    print First([false,false,false]), " ", Charge({0}), "\n";
    print First([true,false,false]), " ", Charge({0,1}), "\n";
    print First([false,true,false]), " ", Charge({0}), "\n";
    print First([true,true,false]), " ", Charge({0,1}), "\n";
    print First([false,false,true]), " ", Charge({0}), "\n";
    print First([true,false,true]), " ", Charge({0,1}), "\n";
    print First([false,true,true]), " ", Charge({0}), "\n";
    print First([true,true,true]), " ", Charge({0,1}), "\n";
  }
}
