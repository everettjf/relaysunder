# package_windows_store.ps1 — Package the verified Windows export as an MSIX candidate.
# Read docs/WINDOWS_STORE.md before use. Identity values must come from Partner Center for Store submission.
param(
    [Parameter(Mandatory=$true)][string]$IdentityName,
    [Parameter(Mandatory=$true)][string]$Publisher,
    [Parameter(Mandatory=$true)][string]$PublisherDisplayName,
    # Keep in step with application/config/version in project.godot (four components for MSIX).
    [string]$Version = '0.12.0.0'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$source = Join-Path $root 'dist/windows'
$stage = Join-Path $root 'dist/windows-store-stage'
$output = Join-Path $root 'dist/RelaySunder-Windows-x64-store-candidate.msix'
$template = Join-Path $root 'Assets/Brand/relaysunder-macos-v1.png'
$makeAppx = Get-ChildItem 'C:\Program Files (x86)\Windows Kits\10\bin' -Filter makeappx.exe -Recurse -ErrorAction Stop |
    Where-Object { $_.DirectoryName -match '\\x64$' } |
    Sort-Object FullName -Descending | Select-Object -First 1 -ExpandProperty FullName
if (!$makeAppx) { throw 'Windows SDK MakeAppx.exe (x64) is required.' }
if (!(Test-Path (Join-Path $source 'RelaySunder.exe')) -or !(Test-Path (Join-Path $source 'RelaySunder.pck'))) {
    throw 'Export dist/windows first.'
}
if (!(Test-Path (Join-Path $source 'data_RS_windows_x86_64/RS.dll'))) { throw 'Missing self-contained .NET export.' }
if (!(Test-Path $template)) { throw 'Missing RelaySunder brand icon.' }
if ($IdentityName -notmatch '^[A-Za-z0-9][A-Za-z0-9._-]{2,49}$') { throw 'Invalid MSIX identity name.' }
if ($Publisher -notmatch '^CN=') { throw 'Publisher must be the exact Partner Center publisher distinguished name (CN=...).' }
if ($Version -notmatch '^\d+\.\d+\.\d+\.\d+$') { throw 'Version must have four numeric components.' }

if (![IO.Path]::GetFullPath($stage).StartsWith([IO.Path]::GetFullPath((Join-Path $root 'dist')) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove a stage outside dist.'
}
if (Test-Path $stage) {
    if ((Get-Item -LiteralPath $stage -Force).LinkType) { throw 'Refusing a symlink stage.' }
    Remove-Item -LiteralPath $stage -Recurse -Force
}
New-Item -ItemType Directory -Path $stage | Out-Null
foreach ($name in @('RelaySunder.exe', 'RelaySunder.pck')) { Copy-Item -LiteralPath (Join-Path $source $name) -Destination $stage }
foreach ($name in @('data_RS_windows_x86_64', 'Licenses')) { Copy-Item -LiteralPath (Join-Path $source $name) -Destination $stage -Recurse }
New-Item -ItemType Directory -Path (Join-Path $stage 'Images') | Out-Null
Add-Type -AssemblyName System.Drawing
$icon = [System.Drawing.Image]::FromFile($template)
try {
    foreach ($size in @(44, 150, 50)) {
        $bitmap = New-Object System.Drawing.Bitmap($size, $size)
        try {
            $graphics = [System.Drawing.Graphics]::FromImage($bitmap)
            try {
                $graphics.InterpolationMode = [System.Drawing.Drawing2D.InterpolationMode]::HighQualityBicubic
                $graphics.DrawImage($icon, 0, 0, $size, $size)
            } finally { $graphics.Dispose() }
            $bitmap.Save((Join-Path $stage "Images/Icon$size.png"), [System.Drawing.Imaging.ImageFormat]::Png)
        } finally { $bitmap.Dispose() }
    }
} finally { $icon.Dispose() }

function EscapeXml([string]$value) { return [System.Security.SecurityElement]::Escape($value) }
$nameXml = EscapeXml $IdentityName
$publisherXml = EscapeXml $Publisher
$publisherDisplayXml = EscapeXml $PublisherDisplayName
$manifest = @"
<?xml version="1.0" encoding="utf-8"?>
<Package xmlns="http://schemas.microsoft.com/appx/manifest/foundation/windows10"
         xmlns:uap="http://schemas.microsoft.com/appx/manifest/uap/windows10"
         xmlns:uap10="http://schemas.microsoft.com/appx/manifest/uap/windows10/10"
         xmlns:rescap="http://schemas.microsoft.com/appx/manifest/foundation/windows10/restrictedcapabilities">
  <Identity Name="$nameXml" Publisher="$publisherXml" Version="$Version" ProcessorArchitecture="x64" />
  <Properties>
    <DisplayName>RelaySunder</DisplayName>
    <PublisherDisplayName>$publisherDisplayXml</PublisherDisplayName>
    <Description>RelaySunder strategy game</Description>
    <Logo>Images\Icon50.png</Logo>
  </Properties>
  <Resources><Resource Language="en-us" /><Resource Language="zh-cn" /></Resources>
  <Dependencies><TargetDeviceFamily Name="Windows.Desktop" MinVersion="10.0.19041.0" MaxVersionTested="10.0.26100.0" /></Dependencies>
  <Capabilities><rescap:Capability Name="runFullTrust" /></Capabilities>
  <Applications>
    <Application Id="RelaySunder" Executable="RelaySunder.exe" uap10:RuntimeBehavior="packagedClassicApp" uap10:TrustLevel="mediumIL">
      <uap:VisualElements DisplayName="RelaySunder" Description="RelaySunder strategy game"
                          Square150x150Logo="Images\Icon150.png" Square44x44Logo="Images\Icon44.png" BackgroundColor="#20242A" />
    </Application>
  </Applications>
</Package>
"@
[IO.File]::WriteAllText((Join-Path $stage 'AppxManifest.xml'), $manifest, (New-Object System.Text.UTF8Encoding($false)))
if (Test-Path $output) { Remove-Item -LiteralPath $output -Force }
& $makeAppx pack /d $stage /p $output /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw "MakeAppx failed with exit $LASTEXITCODE" }
$verify = Join-Path $root 'dist/windows-store-verify'
if (![IO.Path]::GetFullPath($verify).StartsWith([IO.Path]::GetFullPath((Join-Path $root 'dist')) + [IO.Path]::DirectorySeparatorChar, [StringComparison]::OrdinalIgnoreCase)) {
    throw 'Refusing to remove a verification directory outside dist.'
}
if (Test-Path $verify) {
    if ((Get-Item -LiteralPath $verify -Force).LinkType) { throw 'Refusing a symlink verification directory.' }
    Remove-Item -LiteralPath $verify -Recurse -Force
}
& $makeAppx unpack /p $output /d $verify /o | Out-Null
if ($LASTEXITCODE -ne 0) { throw "MSIX unpack validation failed with exit $LASTEXITCODE" }
foreach ($original in Get-ChildItem -LiteralPath $stage -Recurse -File) {
    $name = $original.FullName.Substring($stage.Length + 1)
    $extracted = Join-Path $verify $name
    if (!(Test-Path $extracted) -or (Get-FileHash $original -Algorithm SHA256).Hash -ne (Get-FileHash $extracted -Algorithm SHA256).Hash) {
        throw "MSIX payload mismatch: $name"
    }
}
$hash = (Get-FileHash $output -Algorithm SHA256).Hash.ToLowerInvariant()
[IO.File]::WriteAllText((Join-Path $root 'dist/SHA256SUMS-Windows-Store.txt'), "$hash  $(Split-Path $output -Leaf)`n")
Write-Host "WINDOWS_STORE_MSIX_OK: $output SHA256=$hash (all staged files matched; unsigned; identity must match Partner Center)"
