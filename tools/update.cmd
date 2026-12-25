@echo off
setlocal
rem Puts changes of the code, the rules and the interface into the packed game. Run tools\rules.cmd first if the rules changed.
rem Run it after the commit: play.cmd compares the version it writes with the last commit.
for %%R in ("%~dp0..") do set ROOT=%%~fR
set GAME=%ROOT%\unreal\Packed\RaidFight
if not exist "%GAME%" (echo Nothing is packed yet. Run tools\pack.cmd first. & exit /b 1)
call "D:\UE_5.9\Engine\Build\BatchFiles\Build.bat" RaidFight Win64 Development "%ROOT%\unreal\RaidFight.uproject" -WaitMutex -NoHotReloadFromIDE || exit /b 1
rem a file in use can be renamed, but not replaced
del "%GAME%\*.inuse" /s /q >nul 2>nul
ren "%GAME%\Binaries\Win64\RaidFight.exe" RaidFight.exe.%RANDOM%.inuse
ren "%GAME%\ThirdParty\RaidRules\RaidRules.dll" RaidRules.dll.%RANDOM%.inuse
copy /y "%ROOT%\unreal\Binaries\Win64\RaidFight.exe" "%GAME%\Binaries\Win64\" >nul || exit /b 1
copy /y "%ROOT%\unreal\ThirdParty\RaidRules\RaidRules.dll" "%GAME%\ThirdParty\RaidRules\" >nul || exit /b 1
robocopy "%ROOT%\unreal\Interface" "%GAME%\Interface" /mir /njh /njs /ndl /nfl >nul
call "%~dp0version.cmd"
>"%ROOT%\unreal\Packed\version.txt" echo %VERSION%
echo Done.
exit /b 0
