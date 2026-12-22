# Build-Setup.ps1 - reproducible offline builder for ArabicCompilerG11-Setup.exe
# Requires: dotnet SDK + .NET Framework csc.exe (both inbox, no internet needed)
$ErrorActionPreference = "Stop"
$here = Split-Path -Parent $MyInvocation.MyCommand.Path
$root = Split-Path -Parent $here
Set-Location $root

Write-Host "[1/5] Publishing compiler (single-file, self-contained)..."
dotnet publish "compilers_l\compilers_l.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "installer\single" | Out-Null

Write-Host "[2/5] Publishing editor (single-file, self-contained)..."
dotnet publish "ArabicCompilerEditor\ArabicCompilerEditor.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "installer\single_editor" | Out-Null

Write-Host "[3/5] Assembling package..."
New-Item -ItemType Directory -Path "installer\package" -Force | Out-Null
Copy-Item -LiteralPath "installer\single\compilers_l.exe" -Destination "installer\package\compilers_l.exe" -Force
Copy-Item -LiteralPath "installer\single_editor\ArabicCompilerEditor.exe" -Destination "installer\package\PREXE-G11.exe" -Force
Copy-Item -Path "test_programs\*.arb" -Destination "installer\package\" -Force
Copy-Item -LiteralPath "release\README.txt" -Destination "installer\package\README.txt" -Force
# NOTE: Install.bat / Uninstall.bat live in installer\package (do NOT run them from here -
# they move *.arb out of their own folder when executed!)

Write-Host "[4/5] Zipping payload..."
if (Test-Path -LiteralPath "installer\payload.zip") { Remove-Item -LiteralPath "installer\payload.zip" -Force }
Compress-Archive -Path "installer\package\*" -DestinationPath "installer\payload.zip" -CompressionLevel Optimal -Force

Write-Host "[5/5] Compiling stub + appending payload..."
& "C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /target:winexe /optimize /reference:System.IO.Compression.FileSystem.dll /reference:System.Windows.Forms.dll /out:"installer\stub.exe" "installer\SetupStub.cs"
if ($LASTEXITCODE -ne 0) { throw "stub compile failed" }

$stub = "installer\stub.exe"; $zip = "installer\payload.zip"; $setup = "installer\ArabicCompilerG11-Setup.exe"
$stubLen = (Get-Item -LiteralPath $stub).Length
$a = [IO.File]::OpenRead($stub); $b = [IO.File]::OpenRead($zip); $o = [IO.File]::Create($setup)
try { $a.CopyTo($o); $b.CopyTo($o); $o.Write([BitConverter]::GetBytes([int64]$stubLen), 0, 8) }
finally { $a.Close(); $b.Close(); $o.Close() }

Get-ChildItem -LiteralPath $setup | Select-Object Name, Length
Write-Host "DONE: $setup"
