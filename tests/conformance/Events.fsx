// Exhaust the old/data/enable/hardware truth table in each byte lane for all strobes.
// Each bit position exercises a different combination in parallel, then rotate
// the truth table so every position sees all sixteen combinations.
open System.IO
let path = Path.GetFullPath fsi.CommandLineArgs[1]
if not (Directory.Exists(Path.GetDirectoryName path)) then failwith "Missing results directory"
let trace = ResizeArray<string>()
trace.Add("0 00 00000000 0 0000 0 00001234")
for strobe in 0..15 do
    for rotation in 0..15 do
        let mutable initial, data, events, expected = 0u, 0u, 0u, 0u
        for bit in 0..15 do
            let value = (rotation + bit) % 16
            let old, clear, enable, raiseEvent = value &&& 1 <> 0, value &&& 2 <> 0, value &&& 4 <> 0, value &&& 8 <> 0
            let active = if bit < 8 then strobe &&& 5 = 5 else strobe &&& 10 = 10
            let mask = 1u <<< bit
            if old then initial <- initial ||| mask
            if clear then data <- data ||| mask
            if enable then data <- data ||| (mask <<< 16)
            if raiseEvent then events <- events ||| mask
            if raiseEvent || (old && not (active && enable && clear)) then expected <- expected ||| mask
        // Full clear and concurrent set establish the next initial state.
        trace.Add(sprintf "1 00 FFFFFFFF F %04X 0 00000000" initial)
        trace.Add(sprintf "0 00 00000000 0 0000 0 %08X" initial)
        trace.Add(sprintf "1 00 %08X %X %04X 0 00000000" data strobe events)
        trace.Add(sprintf "0 00 00000000 0 0000 0 %08X" expected)
File.WriteAllLines(path, trace)
printfn "Masked events %d transactions" trace.Count
