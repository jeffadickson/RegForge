# Replaying a randomized failure

[Manual](index.md) · Compiler and host workflows

Save the failing seed or recheck token, library version and exact generator definitions together. Shrinking depends on generator structure. Preserve the smallest concrete example as a separate regression so it survives future generator edits.

## Run the example

Use the [checkout setup](index.md) in a PowerShell session.

```powershell
if (!(Test-Path -LiteralPath 'tests/RegForge.Tests' -PathType Container)) { throw 'Missing tests' }
dotnet test tests/RegForge.Tests -c Release --filter FullyQualifiedName~RegisterPropertyTests
```

## What to check

For the calibration case, use exponent 53 and raw key 1. Expect the stored reading before unit conversion. Then sample the next segment midpoint. The first assertion detects cancellation and the second catches a shortcut that incorrectly replaces interpolation.

## Inside the example

[tests/RegForge.Tests/RegisterPropertyTests.cs, line 89](https://github.com/jeffadickson/RegForge/blob/main/tests/RegForge.Tests/RegisterPropertyTests.cs#L89)

```text
    public void InteriorKnotRetainsStoredValue()
    {
        // A small middle reading can disappear when interpolating from the
        // previous point. Exact table keys must return the stored reading.
        Assert.True(ExactKnot(53, 1)); // Minimized counterexample from issue #16.
        var property = from exponent in HGen.Int32(HRange.Constant(1, 80)).ForAll()
                       from code in HGen.Int32(HRange.Constant(1, 4094)).ForAll()
                       select ExactKnot(exponent, code);
        property.Check();
    }

    private static bool ExactKnot(int exponent, int code)
```

Continue with [Verification evidence](evidence.md).
