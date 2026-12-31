[CmdletBinding()]
param([switch]$Tests,[switch]$Preview)
$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$csc = Join-Path $framework 'csc.exe'
if (!(Test-Path -LiteralPath $csc)) {throw 'The .NET Framework 4.8 x64 compiler is required.'}
Push-Location $PSScriptRoot
try {
    $folder = if ($Tests) {'qa'} elseif ($Preview) {'bin\preview'} else {'bin'}
    if (!(Test-Path -LiteralPath $folder)) { [void](New-Item -Path $folder -ItemType Directory) }
    $arguments = @('/nologo','/noconfig','/platform:x64','/codepage:65001','/optimize+','/debug-','/warn:4','/win32manifest:App.manifest','/win32icon:ThreadKite.ico','/resource:ThreadKite.ico,ThreadKite.ico')
    if ($Tests) {$arguments += @('/target:exe','/define:TESTS','/main:ThreadKite.Checks','/out:qa\Check.exe')}
    elseif ($Preview) {$arguments += @('/target:winexe','/define:PREVIEW','/main:ThreadKite.Program','/out:bin\preview\ThreadKite.Preview.exe')}
    else {$arguments += @('/target:winexe','/main:ThreadKite.Program','/out:bin\ThreadKite.exe')}
    foreach ($lib in @('System','System.Core','System.Drawing','System.Security','System.Web.Extensions','System.Windows.Forms','System.Xaml','System.Xml','System.Xml.Linq','WPF\PresentationCore','WPF\PresentationFramework','WPF\WindowsBase','WPF\UIAutomationProvider','WPF\UIAutomationTypes')) {
        $arguments += '/reference:' + (Join-Path $framework ($lib+'.dll'))
    }
    $arguments += @(Get-ChildItem -LiteralPath . -File -Filter '*.cs' | Sort-Object Name | ForEach-Object {$_.Name})
    if ($Tests) {$arguments += @(Get-ChildItem -LiteralPath '.\tests' -File -Filter '*.cs' | ForEach-Object {$_.FullName})}
    foreach($item in Get-ChildItem -LiteralPath . -File -Filter '*.xaml') {$arguments += '/resource:' + $item.Name + ',' + $item.Name}
    & $csc @arguments
    if($LASTEXITCODE -ne 0) {throw 'Compilation failed'}
} finally {Pop-Location}
