@echo off
rem Puts changes of the code, the rules and the interface into the packed game. Run rules.cmd first if the rules changed.
set GAME=%~dp0unreal\Packed\RaidFight
if not exist "%GAME%" (echo Nothing is packed yet. Run pack.cmd first. & exit /b 1)
call "D:\UE_5.9\Engine\Build\BatchFiles\Build.bat" RaidFight Win64 Development "%~dp0unreal\RaidFight.uproject" -WaitMutex -NoHotReloadFromIDE || exit /b 1
rem a file in use can be renamed, but not replaced
del "%GAME%\*.inuse" /s /q >nul 2>nul
ren "%GAME%\Binaries\Win64\RaidFight.exe" RaidFight.exe.%RANDOM%.inuse
ren "%GAME%\ThirdParty\RaidRules\RaidRules.dll" RaidRules.dll.%RANDOM%.inuse
copy /y "%~dp0unreal\Binaries\Win64\RaidFight.exe" "%GAME%\Binaries\Win64\" >nul || exit /b 1
copy /y "%~dp0unreal\ThirdParty\RaidRules\RaidRules.dll" "%GAME%\ThirdParty\RaidRules\" >nul || exit /b 1
robocopy "%~dp0unreal\Interface" "%GAME%\Interface" /mir /njh /njs /ndl /nfl >nul
echo Done.
exit /b 0
