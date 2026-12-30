[CmdletBinding()]
param([Parameter(Mandatory)][string]$GuidePath)
$ErrorActionPreference='Stop'
$file=(Resolve-Path -LiteralPath $GuidePath).ProviderPath
if([IO.Path]::GetExtension($file) -ne '.cjs'){throw 'Expected a trusted local guide.cjs'}
$folder=Join-Path $env:LOCALAPPDATA 'ThreadKite\Desktop'
$dest=Join-Path $folder 'catalog.dpapi'
if(Test-Path -LiteralPath $dest) { throw 'A local catalog already exists.' }
$raw=& node --no-warnings -e "const g=require(process.argv[1]);process.stdout.write(Buffer.from(JSON.stringify({turns:g.turns,roles:g.roles,longTitles:g.longTitles,sharedRoot:g.sharedRoot,questions:g.questions})).toString('base64'))" $file
if($LASTEXITCODE -ne 0 -or !$raw) {throw 'Could not load local catalog'}
$bytes=[Convert]::FromBase64String($raw)
Add-Type -AssemblyName System.Security
$data=[Security.Cryptography.ProtectedData]::Protect($bytes,$null,[Security.Cryptography.DataProtectionScope]::CurrentUser)
[void][IO.Directory]::CreateDirectory($folder)
$stream=[IO.File]::Open($dest,'CreateNew','Write','None')
try { $stream.Write($data,0,$data.Length) } finally {$stream.Dispose()}
Write-Output 'Imported local project catalog.'
