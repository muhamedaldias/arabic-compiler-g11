@echo off
rem Arabic Compiler G11 - per-user installer (no admin needed).
rem All messages are ASCII-only so this script parses on any codepage.
rem Arabic user messages are shown by the Setup.exe dialogs (Unicode).
setlocal
set "SRC=%~dp0"
set "TARGET=%LocalAppData%\Programs\ArabicCompilerG11"

echo =============================================
echo  Arabic Compiler G11 - Setup
echo =============================================
echo.

echo [1/5] Creating folder...
mkdir "%TARGET%" 2>nul
mkdir "%TARGET%\test_programs" 2>nul

echo [2/5] Copying files...
copy /Y "%SRC%compilers_l.exe" "%TARGET%\" >nul
if errorlevel 1 goto fail
copy /Y "%SRC%PREXE-G11.exe" "%TARGET%\" >nul
if errorlevel 1 goto fail
copy /Y "%SRC%README.txt" "%TARGET%\" >nul
copy /Y "%SRC%Uninstall.bat" "%TARGET%\" >nul
move /Y "%SRC%*.arb" "%TARGET%\test_programs\" >nul

echo [3/5] Creating shortcuts...
mkdir "%AppData%\Microsoft\Windows\Start Menu\Programs\Arabic Compiler G11" 2>nul
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut('%AppData%\Microsoft\Windows\Start Menu\Programs\Arabic Compiler G11\Arabic Compiler.lnk');$s.TargetPath='%TARGET%\PREXE-G11.exe';$s.WorkingDirectory='%TARGET%';$s.Save()"
powershell -NoProfile -ExecutionPolicy Bypass -Command "$s=(New-Object -ComObject WScript.Shell).CreateShortcut('%USERPROFILE%\Desktop\Arabic Compiler G11.lnk');$s.TargetPath='%TARGET%\PREXE-G11.exe';$s.WorkingDirectory='%TARGET%';$s.Save()"

echo [4/5] Registering .arb files (current user)...
reg add "HKCU\Software\Classes\.arb" /ve /d "ArabicCompilerG11.arb" /f >nul
reg add "HKCU\Software\Classes\ArabicCompilerG11.arb" /ve /d "Arabic Program" /f >nul
reg add "HKCU\Software\Classes\ArabicCompilerG11.arb\shell\open\command" /ve /d "\"%TARGET%\PREXE-G11.exe\" \"%%1\"" /f >nul

echo [5/5] Registering uninstaller...
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\ArabicCompilerG11" /v DisplayName /d "Arabic Compiler G11" /f >nul
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\ArabicCompilerG11" /v DisplayVersion /d "1.0" /f >nul
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\ArabicCompilerG11" /v Publisher /d "G11 - Compilers Course" /f >nul
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\ArabicCompilerG11" /v InstallLocation /d "%TARGET%" /f >nul
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\ArabicCompilerG11" /v UninstallString /d "%TARGET%\Uninstall.bat" /f >nul
reg add "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\ArabicCompilerG11" /v DisplayIcon /d "%TARGET%\PREXE-G11.exe" /f >nul

echo.
echo =============================================
echo  Done! Installed to: %TARGET%
echo =============================================
echo.
if "%ARBCOMP_SILENT%"=="1" goto end
pause
:end
exit /b 0

:fail
echo.
echo [ERROR] Copy failed. Installation aborted.
if "%ARBCOMP_SILENT%"=="1" exit /b 1
pause
exit /b 1
