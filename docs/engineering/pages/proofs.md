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
