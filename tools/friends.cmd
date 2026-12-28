@echo off
setlocal
rem Makes the version for friends: unreal\PackedFriends\Raid Fight, and the same as a zip beside it. It needs neither Unreal nor .NET nor this folder.
rem Run it right after tools\pack.cmd: it takes what that has just cooked, so friends get the same game. Only the program is built again,
rem as Shipping, without the tools for developers. That one opens the lounge by itself and keeps guilds in %%LOCALAPPDATA%%\RaidFight.
rem Nothing of the player's own guild or settings goes along.
for %%R in ("%~dp0..") do set ROOT=%%~fR
set OUT=%ROOT%\unreal\PackedFriends
set GAME=%OUT%\Raid Fight
if not exist "%ROOT%\unreal\Saved\Cooked\Windows\RaidFight" (echo Nothing is cooked yet. Run tools\pack.cmd first. & exit /b 1)
call "D:\UE_5.9\Engine\Build\BatchFiles\RunUAT.bat" BuildCookRun -project="%ROOT%\unreal\RaidFight.uproject" -noP4 -platform=Win64 -clientconfig=Shipping -build -skipcook -stage -stagingdirectory="%OUT%\Staged" -pak -iostore -nodebuginfo -applocaldirectory="D:\UE_5.9\Engine\Binaries\ThirdParty\AppLocalDependencies" -skipbuildeditor -unattended -utf8output || exit /b 1
if exist "%GAME%" rmdir /s /q "%GAME%"
if exist "%GAME%" (echo The friends' version is still open. Close it and run this again. & exit /b 1)
move "%OUT%\Staged\Windows" "%GAME%" >nul || exit /b 1
del "%GAME%\Manifest_*.txt" >nul 2>nul
copy /y "%~dp0friends\Read me first.txt" "%GAME%\" >nul || exit /b 1
copy /y "%ROOT%\CREDITS.md" "%GAME%\Credits.txt" >nul || exit /b 1
rem Everything big is compressed already, so the zip only holds it together.
if exist "%OUT%\Raid Fight.zip" del "%OUT%\Raid Fight.zip"
"%SystemRoot%\System32\tar.exe" -a -c --options zip:compression=store -f "%OUT%\Raid Fight.zip" -C "%OUT%" "Raid Fight" || exit /b 1
echo Done: %OUT%\Raid Fight.zip
exit /b 0
