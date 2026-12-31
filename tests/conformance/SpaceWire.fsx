// Independent model of examples/02_big_endian_spacewire.rfg.
// Bus byte zero is the first MSB0 byte. Keep state in bus order throughout.
open System
open System.IO
open System.Buffers.Binary
let path = Path.GetFullPath fsi.CommandLineArgs[1]
if not (Directory.Exists(Path.GetDirectoryName path)) then failwith "Missing results directory"
let rows = ResizeArray<string>()
let mutable control = 0x34120A40u
let mutable route = 0x0201CDABu
let mutable unlocked = false
let mutable pending = false

let request write addr data strobes pins =
    let prior =
        match addr with
        | 0 -> if unlocked then 0x03000000u else 0u // step 1 and unlocked bit
        | 4 -> control
        | 8 -> route
        | 12 -> ((pins &&& 255u) <<< 24) ||| ((pins >>> 4) &&& 0xf0u) ||| (if pending then 8u else 0u)
        | _ -> 0u
    let mutable error = addr > 12
    if write then
        let merge old =
            let mutable result = old
            for lane in 0..3 do
                if strobes &&& (1 <<< lane) <> 0 then
                    let mask = 255u <<< (8*lane)
                    result <- (result &&& ~~~mask) ||| (data &&& mask)
            result
        match addr with
        | 0 ->
            unlocked <- not unlocked && data = 0x52575053u
            error <- not unlocked
        | 4 when unlocked -> control <- merge control &&& 0xffffffe0u
        | 4 -> error <- true
        | 8 -> route <- merge route
        | 12 when strobes &&& 1 <> 0 && data &&& 8u <> 0u -> pending <- false
        | _ -> ()
    // A new hardware event wins over a concurrent software clear.
    pending <- pending || pins &&& 0x1000u <> 0u
    // Bus reads observe prior state. Physical outputs reflect the completed
    // transfer in register order, including zeroes for CTRL bits 28..24.
    let physical (word:uint32) = BinaryPrimitives.ReverseEndianness word
    rows.Add(sprintf "%d %02X %08X %X %04X %d %08X %08X%08X" (if write then 1 else 0) addr data strobes pins (if error then 1 else 0) prior (physical control) (physical route))

let read addr = request false addr 0u 0 0xA55u
for addr in [4;8;12;0;16] do read addr
request true 4 0xffffffffu 15 0u
read 4
request true 0 0x53505752u 15 0u // wrong byte order
read 0
request true 0 0x52575053u 15 0u
read 0
for data, strobe, pins in [8u,1,0u; 0u,0,4096u; 8u,2,0u; 0u,1,0u; 8u,1,4096u; 8u,1,0u] do
    request true 12 data strobe pins
    read 12
let rng = Random 74129
for i in 0..4095 do
    let addr = 4 * rng.Next(1,5)
    request true addr (uint32 (rng.NextInt64(1L <<< 32))) (i % 16) (uint32 (rng.Next(8192)))
    request false addr 0u 0 (uint32 (rng.Next(4096)))
File.WriteAllLines(path, rows)
printfn "SpaceWire %d transactions, seed 74129" rows.Count
