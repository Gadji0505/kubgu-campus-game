param(
    [ValidateSet('Build3D','Build3D_Release','Build3D_Memes')][string]$BuildFolder = 'Build3D'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$projectRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$zipPath = Join-Path (Split-Path $projectRoot -Parent) 'KubGU_Campus3D.zip'
if($BuildFolder -eq 'Build3D_Memes') { $zipPath = Join-Path (Split-Path $projectRoot -Parent) 'KubGU_Memes.zip' }
$pendingZip = $zipPath + '.' + [Guid]::NewGuid().ToString('N') + '.tmp'
$fileStream = [IO.File]::Open($pendingZip, [IO.FileMode]::CreateNew)
$archive = New-Object IO.Compression.ZipArchive($fileStream, [IO.Compression.ZipArchiveMode]::Create)
try {
    $files = @()
    foreach ($folder in @('Assets','Packages','ProjectSettings','Docs/References',$BuildFolder)) {
        $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot $folder) -File -Recurse
    }
    $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Docs') -File -Filter '*.docx'
    if($BuildFolder -ne 'Build3D_Memes') { $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Docs') -File -Filter 'KubGU_Демонстрация.avi' }
    $evidence = @('camera-tests.txt','domain-tests.txt','exam-tests.txt','story-exam-tests.txt','campus3d-navigation.txt','campus3d-build.txt','last-retake-release.txt')
    if($BuildFolder -eq 'Build3D_Memes') { $evidence=@('camera-tests.txt','meme-release.txt','meme-playthroughs.txt') }
    $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Evidence') -File | Where-Object Name -In $evidence
    $files += Get-ChildItem -LiteralPath (Join-Path $projectRoot 'Verification') -File | Where-Object Extension -In '.cs','.csproj','.py','.ps1'
    $files += Get-ChildItem -LiteralPath $projectRoot -File | Where-Object Name -In 'CAMPUS3D_README.md','CAMPUS3D_STATUS.md','Open-Unity.cmd','.gitignore'
    foreach ($file in $files | Where-Object { $_.FullName -notmatch '[\\/]VisualAudit[\\/]' } | Sort-Object FullName -Unique) {
        $relative = $file.FullName.Substring($projectRoot.Length + 1).Replace('\','/')
        if ($relative.StartsWith("$BuildFolder/")) {
            $relative = 'Build3D/' + $relative.Substring($BuildFolder.Length + 1)
        }
        [IO.Compression.ZipFileExtensions]::CreateEntryFromFile($archive,$file.FullName,('KubGU_Quest/' + $relative),[IO.Compression.CompressionLevel]::Optimal) | Out-Null
    }
} finally { $archive.Dispose(); $fileStream.Dispose() }
$archive = [IO.Compression.ZipFile]::OpenRead($pendingZip)
try {
    foreach ($required in @('Assets/Scenes/Campus3D.unity','Assets/Prefabs/KubSU_MainBuilding.prefab','Assets/Campus3D/Resources/ProfessorPortrait.png','Build3D/KubGU_Campus3D.exe','Build3D/UnityPlayer.dll','Docs/KubGU_Отчёт_и_руководство.docx','CAMPUS3D_README.md')) {
        if ($null -eq $archive.GetEntry('KubGU_Quest/' + $required)) { throw "Missing: $required" }
    }
    $entryCount = $archive.Entries.Count
} finally { $archive.Dispose() }
Move-Item -LiteralPath $pendingZip -Destination $zipPath -Force
"Archive verified: $entryCount entries; $((Get-Item -LiteralPath $zipPath).Length) bytes."

