using RegForge.Examples;
using RegForge.Hse;

// Run from the checkout root with the same generated fixture as the Python example.
var map = RegMapManifest.LoadFromFile("examples/output/startracker_g4/config/startracker_g4.regmap.json");
var result = MissionConsole.Run(map);
Console.WriteLine($"Recovered {result.Retries} retries across {result.Frames} logical frames.");
