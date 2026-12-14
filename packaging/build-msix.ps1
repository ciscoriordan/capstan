<#
.SYNOPSIS
  Builds Capstan as an MSIX bundle (x64 + arm64) for the Microsoft Store.

.DESCRIPTION
  Upload the resulting .msixbundle to Partner Center unsigned; the Store signs it.
  Use -SignForLocalTest to also produce a copy signed with a throwaway
  self-signed certificate so you can install and test it on your own PC.

  The identity values come from Partner Center:
  Apps and games > Capstan > Product management > Product identity.

.EXAMPLE
  ./packaging/build-msix.ps1 -Version 1.1.0 `
    -IdentityName "12345FranciscoRiordan.Capstan" `
    -Publisher "CN=XXXXXXXX-XXXX-XXXX-XXXX-XXXXXXXXXXXX" `
    -PublisherDisplayName "Francisco Riordan"
#>
param(
    [Parameter(Mandatory)] [string] $Version,
    [Parameter(Mandatory)] [string] $IdentityName,
    [Parameter(Mandatory)] [string] $Publisher,
    [Parameter(Mandatory)] [string] $PublisherDisplayName,
    [string[]] $Architectures = @('x64', 'arm64'),
    [string] $OutDir = (Join-Path $PSScriptRoot '..\artifacts'),
    [switch] $SignForLocalTest
)

$ErrorActionPreference = 'Stop'
$root = Resolve-Path (Join-Path $PSScriptRoot '..')

# Store packages need a four-part version with the last part 0.
$parts = $Version.TrimStart('v').Split('.')
while ($parts.Count -lt 3) { $parts += '0' }
$packageVersion = "$($parts[0]).$($parts[1]).$($parts[2]).0"

function Find-SdkTool([string] $name) {
    $kits = Join-Path ${env:ProgramFiles(x86)} 'Windows Kits\10\bin'
    $tool = Get-ChildItem $kits -Directory |
        Where-Object { $_.Name -match '^10\.' } |
        Sort-Object { [version]$_.Name } -Descending |
        ForEach-Object { Join-Path $_.FullName "x64\$name" } |
        Where-Object { Test-Path $_ } |
        Select-Object -First 1
    if (-not $tool) { throw "$name not found. Install the Windows 10/11 SDK." }
    return $tool
}

function Invoke-Tool([string] $exe, [string[]] $toolArgs) {
    & $exe @toolArgs
    if ($LASTEXITCODE -ne 0) { throw "$(Split-Path $exe -Leaf) failed with exit code $LASTEXITCODE" }
}

$makeappx = Find-SdkTool 'makeappx.exe'
$makepri = Find-SdkTool 'makepri.exe'

$work = Join-Path $root 'obj\msix'
Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $work, $OutDir | Out-Null
$OutDir = Resolve-Path $OutDir

$bundleDir = Join-Path $work 'bundle'
New-Item -ItemType Directory -Force -Path $bundleDir | Out-Null

foreach ($arch in $Architectures) {
    Write-Host "== Building $arch" -ForegroundColor Cyan
    $layout = Join-Path $work "layout-$arch"

    dotnet publish (Join-Path $root 'Capstan.csproj') -c Release -r "win-$arch" --self-contained true `
        -p:Version=$Version -p:PublishReadyToRun=true -o $layout
    if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed for $arch" }

    Copy-Item (Join-Path $PSScriptRoot 'Assets') (Join-Path $layout 'Assets') -Recurse -Force

    $manifest = Get-Content (Join-Path $PSScriptRoot 'Package.appxmanifest') -Raw
    $manifest = $manifest.
        Replace('$IDENTITY_NAME$', $IdentityName).
        Replace('$IDENTITY_PUBLISHER$', [Security.SecurityElement]::Escape($Publisher)).
        Replace('$PUBLISHER_DISPLAY_NAME$', [Security.SecurityElement]::Escape($PublisherDisplayName)).
        Replace('$VERSION$', $packageVersion).
        Replace('$ARCH$', $arch)
    Set-Content (Join-Path $layout 'AppxManifest.xml') $manifest -Encoding UTF8

    # resources.pri lets Windows pick the right scale of each logo.
    $priConfig = Join-Path $work "priconfig-$arch.xml"
    Invoke-Tool $makepri @('createconfig', '/cf', $priConfig, '/dq', 'en-US', '/pv', '10.0.0', '/o')
    Invoke-Tool $makepri @('new', '/pr', $layout, '/cf', $priConfig, '/mn', (Join-Path $layout 'AppxManifest.xml'), '/of', (Join-Path $layout 'resources.pri'), '/o')

    $msix = Join-Path $bundleDir "Capstan_${packageVersion}_$arch.msix"
    Invoke-Tool $makeappx @('pack', '/d', $layout, '/p', $msix, '/o')
}

$bundle = Join-Path $OutDir "Capstan_$packageVersion.msixbundle"
Invoke-Tool $makeappx @('bundle', '/d', $bundleDir, '/p', $bundle, '/bv', $packageVersion, '/o')
Write-Host "Store upload: $bundle" -ForegroundColor Green

if ($SignForLocalTest) {
    $signtool = Find-SdkTool 'signtool.exe'
    $cert = New-SelfSignedCertificate -Type Custom -Subject $Publisher -KeyUsage DigitalSignature `
        -FriendlyName 'Capstan local test' -CertStoreLocation 'Cert:\CurrentUser\My' `
        -TextExtension @('2.5.29.37={text}1.3.6.1.5.5.7.3.3', '2.5.29.19={text}')
    $testBundle = Join-Path $OutDir "Capstan_${packageVersion}_localtest.msixbundle"
    Copy-Item $bundle $testBundle -Force
    Invoke-Tool $signtool @('sign', '/fd', 'SHA256', '/sha1', $cert.Thumbprint, '/s', 'My', $testBundle)
    $cer = Join-Path $OutDir 'Capstan_localtest.cer'
    Export-Certificate -Cert $cert -FilePath $cer | Out-Null
    Write-Host "Local test copy: $testBundle" -ForegroundColor Yellow
    Write-Host "Trust it once (admin PowerShell): Import-Certificate -FilePath '$cer' -CertStoreLocation Cert:\LocalMachine\TrustedPeople" -ForegroundColor Yellow
}
