param()
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$version=[regex]::Match((Get-Content (Join-Path $repo 'VersionInfo.cs') -Raw),'ReleaseVersion="([0-9.]+)"').Groups[1].Value
$target=Join-Path $repo "artifacts\CaptureStudio-Test-$version"
$null=New-Item -ItemType Directory -Path $target -Force
& (Join-Path $repo 'build.ps1') -OutputDirectory (Join-Path $repo 'dist')
foreach($file in @('CaptureStudio.exe','CaptureStudio.exe.config','CaptureStudio.ico','ocr.ps1')){Copy-Item -LiteralPath (Join-Path $repo "dist\$file") -Destination $target -Force}
'Version de test indépendante : réglages et brouillons locaux séparés, sans mise à jour automatique.' | Set-Content -LiteralPath (Join-Path $target 'test-build.txt') -Encoding utf8
'Décompressez tout le dossier puis ouvrez CaptureStudio.exe. Cette version de test peut fonctionner à côté de la version installée. Impr. écran reste attribué à votre application habituelle. Vos essais sont conservés localement dans CaptureStudio-Test. Pour les mises à jour officielles, utilisez votre version installée.' | Set-Content -LiteralPath (Join-Path $target 'LIRE-MOI.txt') -Encoding utf8
$allowed=@('CaptureStudio.exe','CaptureStudio.exe.config','CaptureStudio.ico','ocr.ps1','test-build.txt','LIRE-MOI.txt')
$files=@(Get-ChildItem -LiteralPath $target -File)
if($files.Count -ne $allowed.Count -or @($files | Where-Object Name -notin $allowed).Count){throw 'Contenu inattendu dans le dossier de distribution'}
Compress-Archive -LiteralPath ($files.FullName) -DestinationPath "$target.zip" -Force
Get-FileHash -LiteralPath "$target.zip" -Algorithm SHA256
