param([string]$Source = (Join-Path $PSScriptRoot 'src43'))
$ErrorActionPreference = 'Stop'
$root = (Resolve-Path $Source).Path
$project = Join-Path $root 'Desktop_Gremlin'
if (!(Test-Path (Join-Path $project 'Desktop_Gremlin.csproj'))) { throw 'Expected a clean Desktop_Gremlin v4.3 checkout.' }
$patch = Join-Path $PSScriptRoot 'desktop-v4.patch'
git -C $root apply --ignore-space-change --whitespace=nowarn --check $patch
if ($LASTEXITCODE) { throw 'Patch mismatch. Use a fresh v4.3 checkout.' }
$files = Get-ChildItem (Join-Path $PSScriptRoot 'csharp') -File | Where-Object { $_.Extension -in '.cs','.xaml' }
foreach ($file in $files) {
    if (Test-Path (Join-Path $project $file.Name)) { throw "File exists: $($file.Name)" }
}
git -C $root apply --ignore-space-change --whitespace=nowarn $patch
if ($LASTEXITCODE) { throw 'Could not apply patch.' }
Copy-Item -LiteralPath $files.FullName -Destination $project
Write-Output "Ready to build: $project"
