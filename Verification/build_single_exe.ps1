$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
Add-Type -AssemblyName System.Drawing
$projectRoot=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$buildRoot=Join-Path $projectRoot 'Build3D_Memes'
$staging=Join-Path $projectRoot 'SingleFile'
New-Item -ItemType Directory -Path $staging -Force | Out-Null
foreach($required in @('KubGU_Campus3D.exe','UnityPlayer.dll','KubGU_Campus3D_Data/Managed/Assembly-CSharp.dll')) {
    if(!(Test-Path -LiteralPath (Join-Path $buildRoot $required))) { throw "Missing game file: $required" }
}
$payload=Join-Path $staging 'payload.zip'
$stream=[IO.File]::Open($payload,[IO.FileMode]::Create)
$zip=New-Object IO.Compression.ZipArchive($stream,[IO.Compression.ZipArchiveMode]::Create)
try {
    Get-ChildItem -LiteralPath $buildRoot -Recurse -File | Where-Object {
        $_.FullName -notmatch '[\\/]VisualAudit[\\/]|DoNotShip|[\\/]Logs[\\/]' -and $_.Extension -notin '.log','.pdb'
    } | Sort-Object FullName | ForEach-Object {
        $relative=$_.FullName.Substring($buildRoot.Length+1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip,$_.FullName,$relative,[IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $zip.Dispose(); $stream.Dispose() }
$hash=(Get-FileHash -LiteralPath $payload -Algorithm SHA256).Hash.ToLowerInvariant()
$source=(Get-Content -LiteralPath (Join-Path $PSScriptRoot 'SingleFileLauncher.cs') -Raw).Replace('PAYLOAD_VERSION',$hash.Substring(0,20))
$generated=Join-Path $staging 'Launcher.generated.cs'
[IO.File]::WriteAllText($generated,$source,[Text.UTF8Encoding]::new($true))
$iconPath=Join-Path $staging 'game.ico'
$icon=[Drawing.Icon]::ExtractAssociatedIcon((Join-Path $buildRoot 'KubGU_Campus3D.exe'))
$iconStream=[IO.File]::Create($iconPath)
try { $icon.Save($iconStream) } finally { $iconStream.Dispose(); $icon.Dispose() }
$output=Join-Path (Split-Path $projectRoot -Parent) 'KubGU_Game.exe'
$compiler=Join-Path $env:WINDIR 'Microsoft.NET/Framework64/v4.0.30319/csc.exe'
& $compiler /nologo /target:winexe /platform:x64 /optimize+ "/out:$output" "/win32icon:$iconPath" "/resource:$payload,KubGU.Payload" /reference:System.IO.Compression.dll /reference:System.IO.Compression.FileSystem.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll $generated
if($LASTEXITCODE -ne 0){throw 'Launcher compilation failed'}
[IO.File]::WriteAllText((Join-Path $staging 'version.txt'),$hash.Substring(0,20))
[IO.File]::WriteAllText(($output+'.sha256'),(Get-FileHash -LiteralPath $output -Algorithm SHA256).Hash.ToLowerInvariant()+'  '+[IO.Path]::GetFileName($output))
Write-Output "Created single EXE: $output; $((Get-Item -LiteralPath $output).Length) bytes; payload=$hash"
