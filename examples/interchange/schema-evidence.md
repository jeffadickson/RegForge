# Independent XML input checks

The hand-authored examples nested.svd and nested.ipxact.xml both passed schema validation in isolated storage under PowerShell 7.7.0 with .NET 11.0.0. Replacing oneToClear with illegalEffect in memory caused both validators to report an enumeration violation. These four checks exercised the fixtures independently of RegForge. They establish neither generated-output conformance nor complete standard support.

| Input | SHA-256 of bytes tested |
| --- | --- |
| [SVD XSD](https://raw.githubusercontent.com/Open-CMSIS-Pack/svd-spec/main/schema/CMSIS-SVD.xsd) | 67F2C16A756D5D3B75A9579D75052655C46A10486261837DB51B7F0B1276A723 |
| [Accellera ZIP archive](https://www.accellera.org/images/downloads/standards/ip-xact/ipxact_schema_files_20250213.zip) | 7E6F068C11CA40BC9EE9843449EFF862E9407EDD6C276D5FAFB68569DCC91CE4 |
| Extracted 1685-2014/index.xsd | A0EF9229FA7AAA40F6B0F8BA5A82EE18805BF4EAB9A6C2F7BE27D1939CD24D98 |
| nested.svd | 673CAAA19D56EAC05152BEDF28EBE4C57F20C74B1142A0CC3CA910659D474103 |
| nested.ipxact.xml | F02D4CB4388D57B315106B1995044145971E5876F0DEA9B51F75F250108332FC |

The external schema files are not redistributed. For independent reproduction, provide the local schema entry paths described in the [translation manual](../../docs/engineering/pages/translate.md). Extract the entire 1685-2014 schema directory first.

```powershell
$dir = 'examples/interchange'
if (!(Test-Path -LiteralPath $dir -PathType Container)) { throw $dir }
foreach ($pair in @(@($env:REGFORGE_SVD_XSD,"$dir/nested.svd"),@($env:REGFORGE_IPXACT_XSD,"$dir/nested.ipxact.xml"))) {
    if (!$pair[0] -or !(Test-Path -LiteralPath $pair[0] -PathType Leaf)) { throw 'Missing schema' }
    $schemas = [System.Xml.Schema.XmlSchemaSet]::new()
    $schemas.XmlResolver = [System.Xml.XmlUrlResolver]::new()
    [void]$schemas.Add([NullString]::Value, $pair[0])
    $schemas.Compile()
    $settings = [System.Xml.XmlReaderSettings]::new()
    $settings.XmlResolver = $null
    $settings.DtdProcessing = 'Prohibit'
    $settings.ValidationType = 'Schema'
    $settings.Schemas = $schemas
    $original = Get-Content -LiteralPath $pair[1] -Raw
    foreach ($fault in @($false,$true)) {
        $body = if ($fault) { $original.Replace('oneToClear','illegalEffect') } else { $original }
        $reader = [System.Xml.XmlReader]::Create([IO.StringReader]::new($body), $settings)
        try {
            while ($reader.Read()) {}
            if ($fault) { throw 'Surviving mutation' }
        } catch [System.Xml.Schema.XmlSchemaValidationException] {
            if (!$fault) { throw }
        } finally { $reader.Dispose() }
    }
}
```

In a separate Windows .NET 11.0 probe, TranslationRegistry translated nested.svd to IP-XACT and nested.ipxact.xml to SVD. Both calls passed validation of the original and generated documents against these schemas. Repeat with ExchangeTests.ExternalSchemasAcceptFixturesAndBothGeneratedDirections and the two paths above. This evidence covers the nested timer fixtures and their generated outputs only.

## Independent SystemRDL compiler

On Windows with Python 3.13 and [systemrdl-compiler 1.33.0](https://pypi.org/project/systemrdl-compiler/1.33.0/), the opt-in `systemrdl2` importer elaborated `channels.rdl` with top `channels`. The exchange JSON kept two distinct channel scopes, byte offsets 0x104 and 0x114, reset 7 on both DIV fields and both `owner` properties set to `firmware`. This case exercises parameter substitution and indexed user properties. It does not qualify the complete language.

The Windows wheel `systemrdl_compiler-1.33.0-cp37-abi3-win_amd64.whl` had SHA-256 `736b230fdaa15e597cb91388e802e3257fd960be63c60203eb70f66f0df02b0d`. The isolated environment used antlr4-python3-runtime 4.13.2, colorama 0.4.6, Markdown 3.11.4 and typing_extensions 4.16.0. The normal native reader does not launch this interpreter.

For an isolated Windows replay, use PowerShell 7 from the source root with an existing scratch directory and Python 3.13 with pip. If a suitable environment already exists, set `REGFORGE_RDL_PYTHON` to its absolute interpreter path and run just the final test command.

```powershell
if (!(Test-Path -LiteralPath 'tests/RegForge.Tests' -PathType Container)) { throw 'Start at the checkout root' }
if (!$scratch -or !(Test-Path -LiteralPath $scratch -PathType Container)) { throw 'Supply an existing scratch directory' }
$prefix = Join-Path (Resolve-Path -LiteralPath $scratch).Path ('regforge-rdl-' + [Guid]::NewGuid().ToString('N'))
if (Test-Path -LiteralPath $prefix) { throw $prefix }
python -m venv --without-pip $prefix
if ($LASTEXITCODE -or !(Test-Path -LiteralPath $prefix -PathType Container)) { throw 'Unable to create environment' }
$scripts = Join-Path $prefix 'Scripts'
if (!(Test-Path -LiteralPath $scripts -PathType Container)) { throw $scripts }
$env:REGFORGE_RDL_PYTHON = Join-Path $scripts 'python.exe'
python -m pip --python $env:REGFORGE_RDL_PYTHON install --no-compile --only-binary=:all: systemrdl-compiler==1.33.0 antlr4-python3-runtime==4.13.2 colorama==0.4.6 Markdown==3.11.4 typing_extensions==4.16.0
if ($LASTEXITCODE) { throw 'Unable to install pinned compiler' }
dotnet test tests/RegForge.Tests -c Release --filter 'FullyQualifiedName~RealCompilerExpandsParameterizedArrayAndUserProperties'
if ($LASTEXITCODE) { throw 'Compiler replay failed' }
```
