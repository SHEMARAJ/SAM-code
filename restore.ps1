$orig = "E:\BlueprintWork\Input\WesternpipsPrivate7.dll"
$ErrorActionPreference = "Stop"
if (-not (Test-Path .\Sam.csproj)) { throw "Run this from the Sam.csproj folder" }
if (-not (Test-Path $orig)) { throw "Original file not found: $orig" }

$root = (Get-Location).Path
$backup = Join-Path $root "..\Sam_broken_binaries_$(Get-Date -f yyyyMMdd_HHmmss)"
$asm = [Reflection.Assembly]::Load([IO.File]::ReadAllBytes($orig))
$names = $asm.GetManifestResourceNames()

function Save-Stream($stream, $relative) {
    $target = Join-Path $root $relative
    if (Test-Path $target) {
        $copy = Join-Path $backup $relative
        New-Item -ItemType Directory -Force (Split-Path $copy) | Out-Null
        Copy-Item $target $copy -Force
    }
    New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
    $out = [IO.File]::Create($target)
    try { $stream.Position = 0; $stream.CopyTo($out) } finally { $out.Dispose() }
    Write-Host "Restored $relative"
}

# 1. Embedded connectors (.dll, .ex4, .ex5)
foreach ($file in Get-ChildItem -File -Filter "Sam.Resources.Embedded.*") {
    $short = $file.Name -replace '^Sam\.Resources\.Embedded\.', ''
    $match = $names | Where-Object { $_.EndsWith(".$short") } | Select-Object -First 1
    if ($match) { Save-Stream $asm.GetManifestResourceStream($match) $file.Name }
    else { Write-Warning "Not found in original: $($file.Name)" }
}

# 2. Images and icons inside WPF .g.resources
foreach ($g in $names | Where-Object { $_.EndsWith(".g.resources") }) {
    $reader = New-Object System.Resources.ResourceReader -ArgumentList $asm.GetManifestResourceStream($g)
    $items = $reader.GetEnumerator()
    while ($items.MoveNext()) {
        if ($items.Key -like "resources/images/*") {
            Save-Stream $items.Value ($items.Key -replace '/', '\')
        }
    }
    $reader.Dispose()
}

# 3. Application icon
$icon = [IO.File]::ReadAllBytes("$root\resources\images\appicon.ico")
$bad = "$([char]0xEF)$([char]0xBF)$([char]0xBD)"
if ([Text.Encoding]::GetEncoding(28591).GetString($icon).Contains($bad)) {
    throw "appicon.ico is still corrupted"
}
Copy-Item "$root\resources\images\appicon.ico" "$root\app.ico" -Force

# 4. Clean and rebuild
Remove-Item .\bin, .\obj -Recurse -Force -ErrorAction SilentlyContinue
dotnet build .\Sam.csproj
