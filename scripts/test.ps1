param([string]$BinaryDirectory=(Join-Path $PSScriptRoot '..\dist'),[switch]$IncludeOcr,[switch]$IncludeNetwork,[switch]$RequireDpiMatrix)
$ErrorActionPreference='Stop'
$repo=[IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$bin=[IO.Path]::GetFullPath($BinaryDirectory)
$compiler=Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$tests=@('VerifyDpiTransition','VerifyWebcamOcr','VerifyHandNavigation','VerifyDurableRecovery','VerifySeriesPrivacy','VerifyUiRefinements','VerifyDocumentTabs','VerifyUiLayout','VerifyLoupePrivacy','VerifyLoupeCenter','VerifyStartupUpdates','VerifyCaptureSeries','VerifyShareApplications','VerifyVideoCropEditing','VerifyVideoEncoder','VerifyVideoSession','VerifyDuplicateGesture','VerifyNavigationRecovery','VerifyImageAdjustments','VerifyInstallerShutdown','VerifyUpdates','VerifyCaptureDelay','VerifyClearCapture','VerifyExportShortcuts')
if($IncludeOcr){$tests+='VerifyOcrSelection'}
if($IncludeNetwork){$tests+='VerifyLiveUpdates'}
foreach($test in $tests){
 & $compiler /nologo /target:exe /win32manifest:"$repo\app.manifest" /out:"$bin\$test.exe" /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll /r:System.Net.Http.dll /r:"$bin\CaptureStudio.exe" (Join-Path $repo "tests\$test.cs") (Join-Path $repo "FrameworkTarget.cs")
 if($LASTEXITCODE -ne 0){throw "Compilation du test $test impossible"}
 Copy-Item -LiteralPath (Join-Path $bin 'CaptureStudio.exe.config') -Destination (Join-Path $bin "$test.exe.config") -Force
 Push-Location $bin
 try{if($test -eq "VerifyLoupeCenter" -and $RequireDpiMatrix){& (Join-Path $bin "$test.exe") --require-dpi-matrix}elseif($test -eq "VerifyWebcamOcr" -and $IncludeOcr){& (Join-Path $bin "$test.exe") --include-ocr}else{& (Join-Path $bin "$test.exe")};if($LASTEXITCODE -ne 0){throw "Echec de $test"}}finally{Pop-Location}
}
