using System.Text;
using RegForge.Core.Translators;

// Out-of-tree host. Use only the published translation API and the installed assembly.
var registry = TranslationRegistry.Standard();
var adapter = new HeaderCsv(TranslationRegistry.ApiVersion);
registry.AddImporter(adapter);
registry.AddExporter(adapter);
if (!registry.Inputs.Contains(adapter.Format) || !registry.Outputs.Contains(adapter.Format))
    throw new InvalidDataException("Missing registered format.");
const string csv = "RegOffset,Register,Field,MSB,LSB,SWAccess,FieldReset\n0,CTRL,MODE,1,0,Rw,2\n";
using var input = new MemoryStream(Encoding.UTF8.GetBytes(HeaderCsv.Header + csv));
var result = registry.Translate(input, adapter.Format, adapter.Format);
if (!result.Success || !result.Output!.StartsWith(HeaderCsv.Header, StringComparison.Ordinal) ||
    !result.Output.Contains("CTRL,MODE,1,0,Rw,Read,2"))
    throw new InvalidDataException(result.Error ?? result.Output);
using var bad = new MemoryStream(Encoding.UTF8.GetBytes(csv));
var failure = registry.Translate(bad, adapter.Format, "exchange");
if (failure.Output != null || failure.Error?.Contains("header") != true)
    throw new InvalidDataException("Unexpected error response.");
foreach (Action action in new Action[]
{
    () => registry.AddImporter(new HeaderCsv(TranslationRegistry.ApiVersion + 1)),
    () => registry.AddExporter(new HeaderCsv(TranslationRegistry.ApiVersion + 1))
})
{
    try { action(); throw new InvalidDataException("Accepted incompatible API."); }
    catch (NotSupportedException) { }
}
if (TranslationRegistry.Standard().Inputs.Contains(adapter.Format))
    throw new InvalidDataException("Leaked registration across hosts.");
Console.WriteLine("External reader, writer, discovery, rejection and version checks passed.");

/// <summary>A small domain adapter. Keep CSV parsing in RegForge and own only the envelope.</summary>
internal sealed class HeaderCsv(int version) : IRegisterImporter, IRegisterExporter
{
    internal const string Header = "board-map-v1\n";
    public string Format => "board-csv";
    public int RequiredApiVersion => version;

    public ExchangeMap Read(Stream stream, TranslationOptions options)
    {
        using var reader = new StreamReader(stream, Encoding.UTF8, leaveOpen: true);
        if (reader.ReadLine() != Header.TrimEnd()) throw new InvalidDataException("Missing board header.");
        using var body = new MemoryStream(Encoding.UTF8.GetBytes(reader.ReadToEnd()));
        return TranslationRegistry.Standard().Read("csv", body, options);
    }

    public string Write(ExchangeMap model, TranslationOptions options)
    {
        var word = model.Block.Registers.Single();
        var field = word.Fields.Single();
        return Header + "RegOffset,Register,Field,MSB,LSB,SWAccess,HWAccess,FieldReset\n" +
            FormattableString.Invariant($"{word.Offset},{word.Name},{field.Name},{field.Msb},{field.Lsb},{field.Access},{field.HwAccess},{field.ResetValue}\n");
    }
}
