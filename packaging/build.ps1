# Microsoft Store uchun MSIX yig'adi. Kerak: Windows, .NET 10 SDK, Windows SDK.
# Natija: publish\store\Notcha-<versiya>.msix (Store'ga) va publish\store\layout (sinash uchun)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
$out = Join-Path $root 'publish\store'
$layout = Join-Path $out 'layout'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }

$id = Get-Content (Join-Path $PSScriptRoot 'identity.json') -Raw -Encoding UTF8 | ConvertFrom-Json
foreach ($k in 'Name', 'Publisher', 'PublisherDisplayName', 'DisplayName') {
    if (-not $id.$k -or $id.$k -match 'BU_YERGA') { throw "packaging\identity.json: '$k' to'ldirilmagan (Partner Center > Product identity)" }
}
[xml]$proj = Get-Content (Join-Path $root 'src\Notcha\Notcha.csproj') -Raw -Encoding UTF8
$version = ([string]$proj.SelectSingleNode('//Version').InnerText).Trim()

dotnet publish (Join-Path $root 'src\Notcha') -c Release -r win-x64 --self-contained true -p:Store=true -p:PublishReadyToRun=true -p:DebugType=none -o $layout
if ($LASTEXITCODE) { throw 'dotnet publish xato berdi' }
Copy-Item (Join-Path $PSScriptRoot 'Assets') $layout -Recurse

$xml = Get-Content (Join-Path $PSScriptRoot 'AppxManifest.xml') -Raw -Encoding UTF8
foreach ($k in 'Name', 'Publisher', 'PublisherDisplayName', 'DisplayName') {
    $xml = $xml.Replace("{$k}", [System.Security.SecurityElement]::Escape($id.$k))
}
$xml = $xml.Replace('{Version}', "$version.0")   # Store to'rtinchi raqam 0 bo'lishini talab qiladi
[IO.File]::WriteAllText((Join-Path $layout 'AppxManifest.xml'), $xml)

$bin = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\makeappx.exe" |
    Sort-Object { [version]$_.Directory.Parent.Name } | Select-Object -Last 1 -ExpandProperty DirectoryName
if (-not $bin) { throw 'Windows SDK topilmadi' }

# Turli o'lchamdagi ikonkalar ro'yxati (resources.pri)
$cfg = Join-Path $out 'priconfig.xml'
& "$bin\makepri.exe" createconfig /cf $cfg /dq uz-Latn-UZ /o
if ($LASTEXITCODE) { throw 'makepri createconfig xato berdi' }
& "$bin\makepri.exe" new /pr $layout /cf $cfg /mn (Join-Path $layout 'AppxManifest.xml') /of (Join-Path $layout 'resources.pri') /o
if ($LASTEXITCODE) { throw 'makepri new xato berdi' }

$msix = Join-Path $out "Notcha-$version.msix"
& "$bin\makeappx.exe" pack /d $layout /p $msix /o
if ($LASTEXITCODE) { throw 'makeappx xato berdi' }
Write-Host "Tayyor: $msix"
