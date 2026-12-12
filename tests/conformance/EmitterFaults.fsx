// Complement Stryker with one deterministic body replacement per emitter.
// Compile a disposable copy only. Every mutant runs through the normal pipeline.
open System
open System.IO
open System.Text.RegularExpressions

let directory p = if not (Directory.Exists p) then failwith p else p
let root = Path.GetFullPath(Path.Combine(__SOURCE_DIRECTORY__, "../..")) |> directory
let examples = Path.Combine(root, "examples") |> directory
let core = Path.Combine(root, "src/RegForge.Core") |> directory
let work = Path.Combine(directory fsi.CommandLineArgs[1], "bodies-" + Guid.NewGuid().ToString("N"))
if Directory.Exists work then failwith work
Directory.CreateDirectory(work) |> ignore
directory work |> printfn "Campaign: %s"
let write name (body:string) = File.WriteAllText(Path.Combine(work,name), body)
let generators = Path.Combine(core, "Generators") |> directory
let names = ResizeArray<string>()
// Only public, block-bodied output methods. Fail if a signature no longer matches
// instead of silently dropping a generator from the campaign.
let signature = Regex(@"(?m)^ +public static (string|List<.+>) ((?:Generate|Render|Wrap)\w*)\([^\r\n]*\)\s*\{")
for path in Directory.GetFiles(core, "*.cs", SearchOption.AllDirectories) |> Array.sort do
    let rel = Path.GetRelativePath(core,path).Replace('\\','/')
    if not (rel.StartsWith("obj/") || rel.StartsWith("bin/")) then
        let source = File.ReadAllText(path)
        let body =
            if not (path.StartsWith(generators + string Path.DirectorySeparatorChar)) then source
            else
                let expected = Regex.Matches(source, @"(?m)^ +public static \S.*? (Generate|Render|Wrap)\w*\(").Count
                if signature.Matches(source).Count <> expected then failwith rel
                signature.Replace(source, MatchEvaluator(fun m ->
                    names.Add(rel + ":" + m.Groups[2].Value)
                    let replacement = if m.Groups[1].Value = "string" then "string.Empty" else "new()"
                    m.Value + sprintf "\nif (global::Fault.Active == %d) return %s;" names.Count replacement))
        write (rel.Replace('/','_')) body
if names.Count = 0 then failwith "No generators found"
write "Bodies.csproj" """<Project Sdk="Microsoft.NET.Sdk">
<PropertyGroup><TargetFramework>net11.0</TargetFramework><OutputType>Exe</OutputType>
<ImplicitUsings>enable</ImplicitUsings><Nullable>enable</Nullable></PropertyGroup></Project>"""
File.WriteAllLines(Path.Combine(work,"names.txt"),names)
write "Probe.cs" """using RegForge.Core;

var cases = Directory.GetFiles(args[0], "*.rfg").Order().ToArray();
var reference = new Dictionary<string,string>();
// Require a clean unmutated baseline and compare it with committed artifacts.
// Keep the full path set to detect omissions even for multi-file generators.
Dictionary<string,string> Run() {
    var output = new Dictionary<string,string>();
    foreach (string file in cases) {
        var result = RegForgePipeline.RunFromFile(file, EmitTargets.All);
        if (result.HasErrors) throw new InvalidDataException(file);
        foreach (var item in result.Files) {
            string path = Path.Combine(args[0], "output", result.Block.Name, item.RelativePath);
            output.Add(path, item.Content.ReplaceLineEndings());
            if (Fault.Active == 0 && File.ReadAllText(path).ReplaceLineEndings() != output[path])
                throw new InvalidDataException(path);
        }
    }
    return output;
}
reference = Run();
var names = File.ReadAllLines(args[1]);
int killed = 0;
foreach (string name in names) {
    ++Fault.Active;
    var actual = Run();
    bool detected = actual.Count != reference.Count || reference.Any(pair =>
        !actual.TryGetValue(pair.Key, out var value) || value != pair.Value);
    if (detected) ++killed;
    Console.WriteLine($"{(detected ? "Killed" : "Survived")} {name}");
}
Console.WriteLine($"{killed}/{names.Length} detected across {cases.Length} inputs");
return killed == names.Length ? 0 : 1;

// Exactly one injected return is selected at a time, in this process only.
internal static class Fault { internal static int Active; }
"""
let cmd = Diagnostics.ProcessStartInfo("dotnet", UseShellExecute=false, WorkingDirectory=work)
for arg in ["run"; "-c"; "Release"; "--"; examples; Path.Combine(work,"names.txt")] do cmd.ArgumentList.Add(arg)
let childProcess = Diagnostics.Process.Start(cmd)
childProcess.WaitForExit()
exit childProcess.ExitCode
