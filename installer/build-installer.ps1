$ErrorActionPreference = "Stop"

$installerRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $installerRoot
$payload = Join-Path $installerRoot "payload"
$output = Join-Path $root "dist\ZYRemoteSetup-v0.7.0.exe"
$sed = Join-Path $installerRoot "ZYRemoteSetup.sed"

Remove-Item -Path $payload -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $payload | Out-Null

Copy-Item -Path (Join-Path $root "dist\pc-agent\*") -Destination $payload -Force
Copy-Item -Path (Join-Path $installerRoot "install.cmd") -Destination $payload -Force

$files = @(Get-ChildItem -Path $payload -File | Sort-Object Name)
$fileStrings = New-Object System.Collections.Generic.List[string]
$sourceEntries = New-Object System.Collections.Generic.List[string]
for ($i = 0; $i -lt $files.Count; $i++) {
    $fileStrings.Add("FILE$i=$($files[$i].Name)")
    $sourceEntries.Add("%FILE$i%=")
}

$sedContent = @"
[Version]
Class=IEXPRESS
SEDVersion=3

[Options]
PackagePurpose=InstallApp
ShowInstallProgramWindow=1
HideExtractAnimation=0
UseLongFileName=1
InsideCompressed=1
CAB_FixedSize=0
CAB_ResvCodeSigning=0
RebootMode=N
InstallPrompt=%InstallPrompt%
DisplayLicense=%DisplayLicense%
FinishMessage=%FinishMessage%
TargetName=%TargetName%
FriendlyName=%FriendlyName%
AppLaunched=install.cmd
PostInstallCmd=<None>
AdminQuietInstCmd=
UserQuietInstCmd=
SourceFiles=SourceFiles

[Strings]
InstallPrompt=Install ZY Remote for the current Windows user?
DisplayLicense=
FinishMessage=ZY Remote has been installed.
TargetName=$output
FriendlyName=ZY Remote Setup
$($fileStrings -join "`r`n")

[SourceFiles]
SourceFiles0=$payload\

[SourceFiles0]
$($sourceEntries -join "`r`n")
"@

Set-Content -Path $sed -Value $sedContent -Encoding ASCII

$iexpress = Join-Path $env:WINDIR "System32\iexpress.exe"
if (!(Test-Path -Path $iexpress)) {
    throw "iexpress.exe was not found."
}

Remove-Item -Path $output -Force -ErrorAction SilentlyContinue
& $iexpress /N /Q $sed

if (!(Test-Path -Path $output)) {
    throw "Installer was not created: $output"
}

Get-Item $output | Select-Object FullName, Length
