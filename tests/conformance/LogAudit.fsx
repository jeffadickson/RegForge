// Load the actual LogForge parser from its Release directory via dotnet fsi --lib.
#r "LogForge.Core.dll"
open System
open System.IO
open LogForge.Core.Protocol

let path = Path.GetFullPath(fsi.CommandLineArgs[1])
if not (Directory.Exists(Path.GetDirectoryName(path))) then failwith "Missing results directory"
let events =
    File.ReadAllLines(path)
    |> Array.mapi (fun i line ->
        let valid, event = LogEventSerializer.TryParseNdjsonLine(line)
        if not valid || isNull event || event.Application <> "RegForge" ||
           String.IsNullOrWhiteSpace(event.RunId) || String.IsNullOrWhiteSpace(event.Message) then
            failwithf "Invalid RegForge event at row %d" (i+1)
        event)

let runs = events |> Array.groupBy _.RunId
let require condition message = if not condition then failwith message
let has stage key =
    events |> Array.exists (fun e -> e.Stage = stage && e.Properties.ContainsKey(key))
require (runs.Length = 4) "Expected four distinct CLI invocations"
for _, run in runs do
    let results = run |> Array.filter (fun e -> e.Stage = "result" && e.Properties.ContainsKey("exitCode"))
    require (results.Length = 1) "Expected one outcome per invocation"
    require (run |> Array.exists (fun e -> e.Stage = "command" && e.ElapsedMs.HasValue)) "Missing command duration"
for stage, key in ["generation","calibrated"; "soc","instances"; "diff","breaking"; "diagnostic","code"] do
    require (has stage key) (sprintf "Missing %s.%s" stage key)
require (events |> Array.exists (fun e -> e.Stage = "result" && string e.Properties["exitCode"] = "2")) "Missing rejected command"
printfn "LogForge accepted %d structured records in %d invocations" events.Length runs.Length
