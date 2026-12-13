// The reference owns only byte arrays and knows nothing about the generated HDL.
// Each write is followed by a read, including rejected addresses and empty strobes.
open System
open System.IO
let path = Path.GetFullPath fsi.CommandLineArgs[1]
if not (Directory.Exists(Path.GetDirectoryName path)) then failwith "Missing output directory"
let rng = Random 51972
let contents = [| [|0x78uy;0x56uy;0x34uy;0x12uy|]; [|1uy;0xefuy;0xcduy;0xabuy|] |]
let rows = ResizeArray<string>()
let issue write address (data:uint32) strobes =
    let valid = address = 0 || address = 4
    let mutable expected = 0u
    if valid then
        let word = contents[address / 4]
        for i in 0..3 do
            expected <- expected ||| (uint32 word[i] <<< (8*i))
            if write && (strobes &&& (1 <<< i)) <> 0 then word[i] <- byte (data >>> (8*i))
    rows.Add(sprintf "%d %02X %08X %X %d %08X %d %d" (if write then 1 else 0) address data strobes
        (if valid then 0 else 1) expected (rng.Next(-3,4)) (rng.Next(0,8)))
for addr in [0;4;8] do issue false addr 0u 0
for i in 0..1023 do
    let address = 4 * rng.Next(3)
    issue true address (uint32 (rng.NextInt64(1L <<< 32))) (i % 16)
    issue false address 0u 0
for addr in [0;4] do issue false addr 0u 0
File.WriteAllLines(path,rows)
printfn "Adapter model %d requests, seed 51972" rows.Count
