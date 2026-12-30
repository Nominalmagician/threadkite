[CmdletBinding()]
param([switch]$NoShortcut)
$ErrorActionPreference='Stop'
$source=Join-Path $PSScriptRoot 'bin\ThreadKite.exe'
if(!(Test-Path -LiteralPath $source -PathType Leaf)){ throw 'Run Build.ps1 first.' }
$directory=Join-Path $env:LOCALAPPDATA 'Programs\ThreadKite'
$target=Join-Path $directory 'ThreadKite.exe'
$name=([string][char]0x7eb8)+[char]0x9e22+[char]0x770b+[char]0x677f
if((Test-Path -LiteralPath $directory) -and ((Get-Item -LiteralPath $directory).Attributes -band [IO.FileAttributes]::ReparsePoint)) { throw 'The application directory cannot be a link.' }
[void][IO.Directory]::CreateDirectory($directory)
$hash=(Get-FileHash -LiteralPath $source -Algorithm SHA256).Hash
if(Test-Path -LiteralPath $target) {
    $file=Get-Item -LiteralPath $target
    if(($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or ($file.VersionInfo.ProductName -ne 'ThreadKite Desktop')) { throw 'An unrelated file already exists at the destination.' }
    if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $hash) {
        $staged=[IO.Path]::Combine($directory,([Guid]::NewGuid().ToString('N')+'.new'))
        [IO.File]::Copy($source,$staged,$false)
        try { [IO.File]::Replace($staged,$target,[NullString]::Value) }
        finally { if(Test-Path -LiteralPath $staged){Remove-Item -LiteralPath $staged} }
    }
} else { [IO.File]::Copy($source,$target,$false) }
if((Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash -ne $hash) {throw 'Installed file hash mismatch.'}
if(!$NoShortcut) {
    $shell=New-Object -ComObject WScript.Shell
    foreach($place in @('DesktopDirectory','Programs')) {
        $path=Join-Path ([Environment]::GetFolderPath($place)) ($name+'.lnk')
        $link=$shell.CreateShortcut($path)
        if((Test-Path -LiteralPath $path) -and $link.TargetPath -ne $target) {throw 'The requested shortcut name is in use.'}
        $link.TargetPath=$target
        $link.WorkingDirectory=$directory
        $link.Description='ThreadKite Desktop'
        $link.Arguments=''
        $link.IconLocation=$target+',0'
        $link.WindowStyle=1
        $link.Save()
        if($shell.CreateShortcut($path).TargetPath -ne $target) {throw 'Shortcut verification failed.'}
        Write-Output $path
    }
}
Write-Output $target
