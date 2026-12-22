@echo off
set "TARGET=%LocalAppData%\Programs\ArabicCompilerG11"

echo Removing Arabic Compiler G11...
taskkill /F /IM PREXE-G11.exe 2>nul
taskkill /F /IM compilers_l.exe 2>nul

del "%AppData%\Microsoft\Windows\Start Menu\Programs\Arabic Compiler G11\Arabic Compiler.lnk" 2>nul
rmdir "%AppData%\Microsoft\Windows\Start Menu\Programs\Arabic Compiler G11" 2>nul
del "%USERPROFILE%\Desktop\Arabic Compiler G11.lnk" 2>nul

reg delete "HKCU\Software\Classes\.arb" /f 2>nul
reg delete "HKCU\Software\Classes\ArabicCompilerG11.arb" /f 2>nul
reg delete "HKCU\Software\Microsoft\Windows\CurrentVersion\Uninstall\ArabicCompilerG11" /f 2>nul

start "" /min cmd /c "ping -n 4 127.0.0.1 >nul & rmdir /S /Q "%TARGET%""
echo Uninstalled.
exit
