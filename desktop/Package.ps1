[CmdletBinding()]
param()
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Push-Location $PSScriptRoot
try {
    $program=Get-Item -LiteralPath 'bin\ThreadKite.exe'
    $version=([Version]$program.VersionInfo.FileVersion).ToString(3)
    $manifest=[xml](Get-Content -Raw -LiteralPath 'App.manifest')
    if($program.VersionInfo.FileVersion -ne $manifest.assembly.assemblyIdentity.version){throw 'Version mismatch. Run Build.ps1 before packaging.'}
    $folder=Join-Path $PSScriptRoot 'dist'
    [void][IO.Directory]::CreateDirectory($folder)
    $source=@('App.manifest','Build.ps1','Install.ps1','Package.ps1','Import-Catalog.ps1','LICENSE','README.md','BUILDING.md','ThreadKite.ico','Resources.xaml',
        'Adapters.cs','Board.cs','BoardData.cs','Codex.cs','Details.cs','Icons.cs','Journal.cs','Model.cs','Program.cs','Reader.cs','Results.cs','Scenery.cs','Settings.cs','Shell.cs','Storage.cs','Visuals.cs',
        'Skin.cs','PaletteControls.cs','Appearance.cs','tests\AppearanceChecks.cs',
        'tests\Checks.cs','tests\Fixtures.cs','tests\Layout.cs','tests\ModelChecks.cs','.gitignore')
    $binary=@('bin\ThreadKite.exe','README.md','LICENSE')
    $checksums=@()
    foreach($kind in @('win-x64','source')) {
        $zipname='ThreadKite-Desktop-'+$version+'-'+$kind+'.zip'
        $target=Join-Path $folder $zipname
        $stage=Join-Path $folder ([Guid]::NewGuid().ToString('N')+'.zip')
        $archive=[IO.Compression.ZipFile]::Open($stage,[IO.Compression.ZipArchiveMode]::Create)
        try{
            $list=if($kind -eq 'win-x64'){$binary}else{$source}
            foreach($name in $list) {
                $file=Get-Item -LiteralPath (Join-Path $PSScriptRoot $name)
                if($file.Attributes -band [IO.FileAttributes]::ReparsePoint){throw 'Unexpected link in package.'}
                $entry=if($kind -eq 'win-x64'){$file.Name}else{'ThreadKite.Desktop/'+$name.Replace('\','/')}
                [void][IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,$entry,[IO.Compression.CompressionLevel]::Optimal)
            }
        } finally {$archive.Dispose()}
        $check=[IO.Compression.ZipFile]::OpenRead($stage)
        try {
            if ($check.Entries.Count -ne $list.Count){ throw 'File count mismatch in package.'}
            foreach($entry in $check.Entries){
                if($entry.Length -lt 1 -or $entry.FullName -match '(?:^|/)\.\./|\.(?:dpapi|jsonl|sqlite|log|pdb)$'){throw 'Unexpected file in package.'}
            }
        } finally {$check.Dispose()}
        if(Test-Path -LiteralPath $target){[IO.File]::Replace($stage,$target,[NullString]::Value)}
        else{[IO.File]::Move($stage,$target)}
        $sum=(Get-FileHash -LiteralPath $target -Algorithm SHA256).Hash.ToLowerInvariant()
        $checksums+=$sum+'  '+$zipname
        Write-Output $target
    }
    $checksums+=((Get-FileHash -LiteralPath $program.FullName -Algorithm SHA256).Hash.ToLowerInvariant()+'  ThreadKite.exe')
    [IO.File]::WriteAllLines((Join-Path $folder 'SHA256SUMS.txt'),[string[]]$checksums,[Text.Encoding]::ASCII)
} finally {Pop-Location}
