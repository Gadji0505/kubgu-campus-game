$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$zipPath = Join-Path (Split-Path $projectRoot -Parent) 'KubGU_Quest.zip'
$fileStream = [IO.File]::Open($zipPath, [IO.FileMode]::Create)
$archive = New-Object IO.Compression.ZipArchive($fileStream, [IO.Compression.ZipArchiveMode]::Create)
try {
    $files = @()
    foreach ($folder in @('Assets','Packages','ProjectSettings','Docs','Build')) {
        $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -File -Recurse
    }
    $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Evidence') -File -Filter '*.txt'
    $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Verification') -File | Where-Object Extension -In '.cs','.csproj','.py','.ps1'
    $files += Get-ChildItem -LiteralPath $projectRoot -File | Where-Object { $_.Extension -In '.md','.cmd' -or $_.Name -eq '.gitignore' }
    foreach ($file in $files | Sort-Object FullName -Unique) {
        $relative = $file.FullName.Substring($projectRoot.Length + 1).Replace('\','/')
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,('KubGU_Quest/' + $relative),[IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $archive.Dispose(); $fileStream.Dispose() }
$archive = [IO.Compression.ZipFile]::OpenRead($zipPath)
try {
    foreach ($required in @('Assets/Scenes/Campus.unity','Assets/Prefabs/CampusWall.prefab','Assets/Scripts/CampusSession.cs','Build/KubGU_Quest.exe','Build/UnityPlayer.dll','Docs/Media/KubGU-demo.avi','Evidence/domain-tests.txt','README.md')) {
        if ($null -eq $archive.GetEntry('KubGU_Quest/' + $required)) { throw "Missing: $required" }
    }
    "Archive verified: $($archive.Entries.Count) entries; $((Get-Item -LiteralPath $zipPath).Length) bytes."
} finally { $archive.Dispose() }
