# Z3 and Dafny proofs

[Manual](index.md) · Verification and evidence

RegForge uses two complementary checks. Z3 searches for a counterexample to a bit-vector identity. Dafny checks the contracts of an integer reference and compiles it to C#. The runner also calls the actual RegForge libraries. Keep the model results separate from implementation tests.

## Run from the checkout root

Use the repository .NET SDK, [Z3](https://github.com/Z3Prover/z3) and [Dafny 4.11.0](https://www.nuget.org/packages/Dafny/4.11.0). The nuget tool targets .NET 8. Both executables must be on the current session's PATH. The solver CLI consumes SMT-LIB directly so production applications do not need solver packages or native bindings. The proof check is optional and separate from verify_all.ps1.

```powershell
$root = $env:CODEX_ARTIFACT_ROOT
if (!$root) { $root = [IO.Path]::GetTempPath() }
foreach ($d in @($root,'scripts','tests/RegForge.Proofs','tests/RegForge.Tests')) {
    if (!(Test-Path -LiteralPath $d -PathType Container)) { throw $d }
}
./scripts/check_proofs.ps1 -Results $root
dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~AddressProofTests
if ($LASTEXITCODE) { throw 'Address regression failed' }
```

The script creates a unique proof directory. Keep RegisterMath.dfy, the generated C# and assembly, reference.log and registers.smt2 together. The program stops on a mismatch, nonzero solver exit, missing answers, unknown result or satisfiable counterexample.

## Field updates and byte order

RF-PROOF-WORD quantifies over a 64-bit word and replacement value with symbolic width and position. Require width from 1 through 64 and a position from zero through 64 minus width. The mask must describe that contiguous slice. The two claims check readback of the truncated input and preservation of all bits outside the mask. For example, inserting binary 101 into bits 5 through 3 of 0xC3 gives 0xEB. Extracting those bits returns 5.

The sixteen wire identities cover both byte orders for lengths one through eight. Each packs selected bytes and puts them back into the same positions. A round trip could preserve an incorrect convention, so the C# basis checks also compare packed bytes with BinaryPrimitives. These checks exclude protocol framing, CRC and the physical bus adapter.

## Error correction

RF-PROOF-ECC takes the matrix directly from HsiaoCode.Create for every supported block width from 4 through 64. For each width the data columns and identity check columns must all differ and have odd weight. For any two distinct odd columns their XOR is even and nonzero. Linearity of parity makes the syndrome of an error pattern independent of the original data. Thus a single fault identifies a unique position, and no pair aliases a single fault.

The runner checks the row masks on each basis vector and executes the decoder on every one- and two-position corruption of the all-zero codeword. These finite runs supplement the algebra. The claims say nothing about three simultaneous errors, scrub timing or synthesis.

## Address windows

RF-PROOF-ADDRESS uses half-open intervals. A window starting at 252 with size four fits under an exclusive limit of 256. A second window starting at 256 would be disjoint but outside this address space. The original checker accepted a window at 0xFFFFFFFFFFFFFFFC with depth two and stride four because the end wrapped in 64-bit arithmetic.

Dafny proves that adding a 64-bit start to a 64-bit stride times a nonnegative 31-bit depth fits in 128 bits. It checks the subtraction form of the bound and disjointness for an ordered pair. DesignRuleChecker uses UInt128 and keeps the largest exclusive end seen in sorted order. A nested short window cannot shrink that boundary. The proof starts with elaborated offsets. It does not verify frontend expression evaluation, the sort or the entire C# loop. AddressProofTests checks the loop against explicit slot sets.

## Fixed-point rounding

RF-PROOF-ROUND defines exact rounding for an integer numerator and positive integer denominator. A positive half tie rounds up and a negative half tie rounds down. The signed residual after rounding is within half a step, with one strict endpoint selected by the sign. The result is then clamped to ordered inclusive bounds.

The compiled reference supplies quarter steps from −130 through 130 to a signed eight-bit field with scale one. These values are exact in binary64. The proof does not generalize to arbitrary floating-point slopes, unit conversions or interpolation. See [calibration](calibration.md) for those tests.

## Register placement

RF-PACK-SEARCH adds Dafny contracts for mask rollback after inserting disjoint bits, equality of legal insertions for identical masks and the capacity lower bound. Their scope is the mathematical operations. The C# search ordering, cache and termination are outside these proofs. See the [packing chapter](packing.md) and [campaign results](evidence.md) for executable checks.

## Replaying a failure

Locate the failing claim by its comment in registers.smt2. Keep the declarations and constraints, place `(get-model)` immediately after the failing `(check-sat)` and before its `(pop)` in a copy, then rerun Z3 on that copy. A model gives candidate inputs for a regression test. An unknown result warrants checking the timeout and solver version. It is never counted as a proof.

The canonical contracts are in docs/compiler.sdoc. See [recorded results](evidence.md) for the measured scope and [bus replay](rtl.md) for the separate HDL checks.

## System verification gate

The optional system gate requires the same tools as the register proofs plus Yosys and
Icarus Verilog (including vvp). Use the normal repository SDK. From the checkout root,
with the tools on PATH and an existing results directory, run

```powershell
$artifacts = $env:CODEX_ARTIFACT_ROOT
if (!$artifacts) { $artifacts = [IO.Path]::GetTempPath() }
foreach ($dir in @($artifacts,'scripts','tests/RegForge.Proofs','tests/RegForge.Tests')) {
    if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
}
./scripts/check_system_proofs.ps1 -Results $artifacts
```

The gate builds BOARD and the coherent-register example from their sources. It logs the
SHA-256 of each uninstrumented design. The reference logic in the two .svh files observes
existing signals and adds one proof output in disposable copies. A healthy design must
produce an UNSAT proof and each of seven one-site mutations must produce a SAT witness.
The gate fails on timeouts, missing responses, changed fault sites and missing waveforms.
The result directory includes the monitored designs, solver logs and JSON counterexamples.
For example, open torn.json as a WaveDrom trace and compare the captured word with
the later live input. An arbitrary pre-state is a single-step witness. Reconstruct a
reachable history before treating it as a device trace.

### What the RTL proof covers

Yosys `async2sync` followed by `sat -seq 2 -prove-skip 1` checks a complete **one-edge
transition**. Inputs and initial state are unconstrained. Each monitor predicts the next
state from the current DUT observations on every edge. The initial prediction is ignored.
This avoids assuming internal state agrees with a separately initialized model. The sampled
reset branch establishes the base case. Applying the same transition at every edge extends
the safety conditions to arbitrarily long histories after reset. The model has one rising
edge per step, two-valued data, stable inputs at the edge and sampled active-low reset.
There is no metastability model, minimum pulse width check, multi-clock guarantee, fairness
assumption or proof that a stalled peripheral eventually responds.

* **G85** compares all 64 address bits of BOARD to five independently specified half-open
  intervals and four-byte alignment. It checks one-hot-or-empty hits, translated byte offsets
  on valid dispatches, backpressure, the selected-slot register and response errors. Misaligned,
  reserved and outside requests produce no dispatch. An accepted miss must become a busy
  transaction with no selected slot, then return an error. The reference uses the reviewed
  BOARD addresses even if the generator changes. It excludes data-lane adaptation inside leaves.
* **G89** uses `examples/coherent/wide.rfg`. It checks both snapshot and both commit groups,
  staged data, live outputs, captured samples, address order, strobes, response errors and valid
  read values. Every bus operation, idle cycle, reset and change of a live hardware input is
  considered. A wrong continuation or partial write cancels that commit sequence. Restarting at
  the first word replaces the partial transaction. Other groups retain their own progress.
  The guarantees apply to this generated direct-bus example. They exclude CDC, protocol wrappers,
  VHDL and interactions with features that the sequence design rules forbid.

### Address arithmetic and packing

**G86** uses unbounded mathematical integers. For byte starts and lengths representable in
64 bits, with the root ending at or below 2^64, a byte in a nested child cannot escape
its parent or hit a sibling beyond the exclusive end. Repeat containment along ancestors.
The sum of a parent base, origin, relative offset and length fits the 128-bit intermediate.
Z3 also produces a legal nested byte and counterexamples for one-byte overlap, missing
containment and 64-bit end wrapping. The C# checks corrupt BOARD windows in memory and
require the actual layout audit to reject them. The SMT proof excludes parsing, expression
evaluation and the implementation of sorting.

**G87 and G88** separate local algebra from implementation evidence. Dafny checks a word
permutation and equal-mask occupancy, exclusive-mask rollback, ordered adjacency, a
single split charge and the first feasible entry in a complete sequence of tested bounds.
The compiled reference exercises all eight three-bound truth tables. Symmetry requires
interchangeable word identities. Equal masks alone do not imply equal preference history.
The first-feasible lemma assumes each bound is answered correctly.

An inductive exchange argument in `Allocation.dfy` now covers a sequence of arbitrary
length. Each step places a prevalidated single-field or atomic-group mask in one
interchangeable word. An exclusive step requires empty occupancy and then seals
the word. For any legal continuation, renaming two words with identical current
masks preserves all later placements. The argument assumes unpinned words,
uniform reservations and no history-dependent preference. Equal residual
masks and identical remaining groups also give the same feasible continuations
at a group boundary. This model does not establish that a particular C# cache
key was constructed at the correct boundary.

The preferred-group proof follows arbitrary word histories by induction and
charges exactly once when the second distinct word is added. In `groups.smt2`,
Z3 checks the normalized 64-bit contiguity predicate against the absence of
a one immediately above a zero, including all-ones overflow. It checks that
a sealed word admits no further nonempty mask and that adjacent positive
widths imply increasing starts. The legal witness and five weakened-rule
witnesses are available in `groups.log`. In particular two equal nonempty
occupancies may hide different preferred memberships. Exchanging them can
add a split, so the optimizer disables that symmetry for soft groups.

`PackingDomainTests` independently enumerates every placement of three labeled fields in
three labeled eight-bit words. Three words suffice because the domain has no pinned
addresses and each field occupies one word. The first two widths range independently from
one through three, extended through five for preferred groups. The third ranges from one
through five. The middle field has alignment one or two. Either bit three is reserved in
every word or there is no hole. All fields are unpinned, ordinary RW, single-policy.
Seven configurations cover ungrouped, together, contiguous, exclusive, ordered,
ordered-contiguous-exclusive and preferred together. Each hard rule applies to the first pair.
The oracle compares feasibility, legality, lower bound, minimum occupied count and minimum
preferred split count against the actual native search across all 1,580 inventories. The regression pins 5,496,552 labeled placements, 286 infeasible
inventories, 38 preferred groups forced to split and 340 kept together. Explicit
invalid placements test the rule oracle. This finite check establishes that pruning loses no
optimum on that domain. It cannot certify individual cache hits, arbitrary inventories,
per-word holes, prior-map relocation or the whole implementation for unrestricted inputs.
