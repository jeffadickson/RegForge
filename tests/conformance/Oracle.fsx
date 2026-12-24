// Independent architectural model of examples/03_minimal_direct.rfg. No generator
// or RegForge assembly is loaded. Each request is followed by the expected response.
open System
open System.IO
let path = Path.GetFullPath(fsi.CommandLineArgs[1])
if not (Directory.Exists(Path.GetDirectoryName(path))) then failwith "Missing output directory"
let random = Random(31831)
let mutable output = 0u
let mutable direction = 0xffu
let mutable pwm = 0x03ff8000u
let samples = ResizeArray<string>()
let transact write address data strobes =
    let pins = uint32 (random.Next(65536))
    let prior =
        match address with
        | 0 -> output
        | 4 -> direction
        | 8 -> pins
        | 12 -> pwm
        | _ -> 0u
    let err = address > 12 || (write && address = 8)
    let enabled lane = strobes &&& (1 <<< lane) <> 0
    // Masked GPIO updates require both the data lane and its corresponding mask lane.
    if write && not err then
        for bit in 0..31 do
            let mask = 1u <<< bit
            let lane = bit / 8
            let update old = (old &&& ~~~mask) ||| (data &&& mask)
            if enabled lane then
                if address = 12 && (bit = 0 || bit >= 8) then pwm <- update pwm
                elif bit < 16 && enabled (lane+2) && (data >>> 16) &&& mask <> 0u then
                    if address = 0 then output <- update output
                    if address = 4 then direction <- update direction
    // Read responses describe prior state. Physical outputs settle after the edge.
    samples.Add(sprintf "%d %02X %08X %X %04X %d %08X %04X%04X%08X" (if write then 1 else 0) address data strobes pins (if err then 1 else 0) prior output direction pwm)

for addr in [0;4;8;12;16] do transact false addr 0u 0
for i in 0..4095 do
    let addr = 4 * random.Next(5)
    transact true addr (uint32 (random.NextInt64(1L <<< 32))) (i % 16)
    transact false addr 0u 0
File.WriteAllLines(path, samples)
printfn "%d transactions, seed 31831" samples.Count
