$ErrorActionPreference = "Stop"

$Root = Split-Path -Parent $MyInvocation.MyCommand.Path
$SrcDir = Join-Path $Root "src"
$VoiceDir = Join-Path $Root "assets\voices"
$OutExe = Join-Path $Root "RoboGuardOLED.exe"
$IconFile = Join-Path $Root "assets\roboguard.ico"

$Csc = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
$FxDir = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
$WpfDir = Join-Path $FxDir "WPF"

$WinMd = Get-ChildItem "C:\Program Files (x86)\Windows Kits\10\UnionMetadata" -Recurse -Filter "Windows.winmd" -ErrorAction SilentlyContinue |
    Where-Object { $_.FullName -notlike "*Facade*" } |
    Select-Object -First 1 -ExpandProperty FullName

if (-not $WinMd) {
    $WinMd = "C:\Program Files (x86)\Windows Kits\10\UnionMetadata\Facade\Windows.WinMD"
}

$Sources = Get-ChildItem $SrcDir -Filter "*.cs" | ForEach-Object { $_.FullName }
$Resources = Get-ChildItem $VoiceDir -Filter "*.mp3" | ForEach-Object { "/resource:$($_.FullName),RoboGuardOLED.Voices.$($_.Name)" }

$Args = @(
    "/nologo",
    "/target:winexe",
    "/platform:x64",
    "/optimize+",
    "/out:$OutExe",
    "/win32icon:$IconFile",
    "/r:System.dll",
    "/r:System.Core.dll",
    "/r:System.Drawing.dll",
    "/r:System.Management.dll",
    "/r:System.Windows.Forms.dll",
    "/r:System.Runtime.Serialization.dll",
    "/r:System.Xml.dll",
    "/r:$WpfDir\UIAutomationClient.dll",
    "/r:$WpfDir\UIAutomationTypes.dll",
    "/r:$WpfDir\WindowsBase.dll",
    "/r:$FxDir\System.Runtime.dll",
    "/r:$FxDir\System.Runtime.WindowsRuntime.dll",
    "/r:$FxDir\System.Runtime.InteropServices.WindowsRuntime.dll",
    "/r:$WinMd"
) + $Resources + $Sources

Write-Host "Compiling RoboGuardOLED.exe with $($Resources.Count) embedded voices (8 Languages Female Voices)..."
& $Csc @Args
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}
Write-Host "Built successfully: $OutExe"
