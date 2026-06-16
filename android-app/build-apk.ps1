param(
    [string]$Configuration = "debug"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$sdk = $env:ANDROID_HOME
if ([string]::IsNullOrWhiteSpace($sdk)) {
    $sdk = Join-Path $env:LOCALAPPDATA "Android\Sdk"
}
$javaHome = "C:\Program Files\Java\jdk-17"
$buildTools = Join-Path $sdk "build-tools\35.0.1"
$platform = Join-Path $sdk "platforms\android-35\android.jar"

$aapt2 = Join-Path $buildTools "aapt2.exe"
$d8 = Join-Path $buildTools "d8.bat"
$zipalign = Join-Path $buildTools "zipalign.exe"
$apksigner = Join-Path $buildTools "apksigner.bat"
$javac = Join-Path $javaHome "bin\javac.exe"
$jar = Join-Path $javaHome "bin\jar.exe"
$keytool = Join-Path $javaHome "bin\keytool.exe"

foreach ($tool in @($aapt2, $d8, $zipalign, $apksigner, $javac, $jar, $keytool, $platform)) {
    if (!(Test-Path -Path $tool)) {
        throw "Missing required tool or file: $tool"
    }
}

function Invoke-Checked {
    param(
        [string]$File,
        [string[]]$Arguments
    )

    & $File @Arguments
    if ($LASTEXITCODE -ne 0) {
        throw "Command failed with exit code $LASTEXITCODE`: $File $($Arguments -join ' ')"
    }
}

$appRoot = Join-Path $root "app"
$manifest = Join-Path $appRoot "src\main\AndroidManifest.xml"
$resDir = Join-Path $appRoot "src\main\res"
$javaDir = Join-Path $appRoot "src\main\java"
$buildDir = Join-Path $root "build\manual"
$compiledRes = Join-Path $buildDir "resources.zip"
$genDir = Join-Path $buildDir "gen"
$classesDir = Join-Path $buildDir "classes"
$classesJar = Join-Path $buildDir "classes.jar"
$dexDir = Join-Path $buildDir "dex"
$resApk = Join-Path $buildDir "resources.apk"
$unalignedApk = Join-Path $buildDir "app-$Configuration-unaligned.apk"
$alignedApk = Join-Path $buildDir "app-$Configuration-aligned.apk"
$outputDir = Join-Path $appRoot "build\outputs\apk\$Configuration"
$finalApk = Join-Path $outputDir "app-$Configuration.apk"

Remove-Item -Path $buildDir -Recurse -Force -ErrorAction SilentlyContinue
New-Item -ItemType Directory -Force -Path $buildDir, $genDir, $classesDir, $dexDir, $outputDir | Out-Null

Invoke-Checked $aapt2 @("compile", "--dir", $resDir, "-o", $compiledRes)
Invoke-Checked $aapt2 @(
    "link",
    "--manifest", $manifest,
    "-I", $platform,
    "--java", $genDir,
    "--min-sdk-version", "23",
    "--target-sdk-version", "35",
    "--version-code", "10",
    "--version-name", "0.7.1",
    "-o", $resApk,
    $compiledRes
)

$javaFiles = @(Get-ChildItem -Path $javaDir, $genDir -Recurse -Filter *.java | ForEach-Object { $_.FullName })
$javacArgs = @("-encoding", "UTF-8", "-source", "17", "-target", "17", "-classpath", $platform, "-d", $classesDir) + $javaFiles
Invoke-Checked $javac $javacArgs
Invoke-Checked $jar @("cf", $classesJar, "-C", $classesDir, ".")
Invoke-Checked $d8 @("--min-api", "23", "--lib", $platform, "--output", $dexDir, $classesJar)

Copy-Item -Path $resApk -Destination $unalignedApk -Force
Invoke-Checked $jar @("uf", $unalignedApk, "-C", $dexDir, "classes.dex")
Invoke-Checked $zipalign @("-p", "-f", "4", $unalignedApk, $alignedApk)

$debugKeystore = Join-Path $env:USERPROFILE ".android\debug.keystore"
if (!(Test-Path -Path $debugKeystore)) {
    New-Item -ItemType Directory -Force -Path (Split-Path -Parent $debugKeystore) | Out-Null
    Invoke-Checked $keytool @(
        "-genkeypair",
        "-keystore", $debugKeystore,
        "-storepass", "android",
        "-keypass", "android",
        "-alias", "androiddebugkey",
        "-keyalg", "RSA",
        "-keysize", "2048",
        "-validity", "10000",
        "-dname", "CN=Android Debug,O=Android,C=US"
    )
}

Invoke-Checked $apksigner @(
    "sign",
    "--ks", $debugKeystore,
    "--ks-key-alias", "androiddebugkey",
    "--ks-pass", "pass:android",
    "--key-pass", "pass:android",
    "--out", $finalApk,
    $alignedApk
)

Invoke-Checked $apksigner @("verify", $finalApk)

Write-Host "APK built: $finalApk"
