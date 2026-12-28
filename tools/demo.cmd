@echo off
setlocal
rem Makes the version for friends: unreal\PackedDemo\Raid Fight, and the same as a zip beside it. It needs neither Unreal nor .NET nor this folder.
rem Run tools\rules.cmd first if the rules changed. The packed game, the player's guild and their settings are not touched.
rem Different from tools\pack.cmd: a Shipping build, which keeps guilds in %%LOCALAPPDATA%%\RaidFight, files are compressed,
rem and textures are smaller, see unreal\Config\Custom\Demo. It is cooked in a folder of its own, so neither disturbs the other.
for %%R in ("%~dp0..") do set ROOT=%%~fR
set PROJECT=%ROOT%\unreal\RaidFight.uproject
set OUT=%ROOT%\unreal\PackedDemo
set GAME=%OUT%\Raid Fight
rem The editor does the packing, and what has to go along is in our code. So it needs the newest code too.
call "D:\UE_5.9\Engine\Build\BatchFiles\Build.bat" RaidFightEditor Win64 Development "%PROJECT%" -WaitMutex -NoHotReloadFromIDE || exit /b 1
call "D:\UE_5.9\Engine\Build\BatchFiles\RunUAT.bat" BuildCookRun -project="%PROJECT%" -noP4 -platform=Win64 -clientconfig=Shipping -build -cook -CookOutputDir="%ROOT%\unreal\Intermediate\DemoCooked" -AdditionalCookerOptions="-CustomConfig=Demo" -stage -stagingdirectory="%OUT%\Staged" -pak -iostore -compressed -nodebuginfo -applocaldirectory="D:\UE_5.9\Engine\Binaries\ThirdParty\AppLocalDependencies" -skipbuildeditor -unattended -utf8output || exit /b 1
if exist "%GAME%" rmdir /s /q "%GAME%"
if exist "%GAME%" (echo The demo is still open. Close it and run this again. & exit /b 1)
move "%OUT%\Staged\Windows" "%GAME%" >nul || exit /b 1
del "%GAME%\Manifest_*.txt" >nul 2>nul
copy /y "%~dp0demo\Read me first.txt" "%GAME%\" >nul || exit /b 1
copy /y "%ROOT%\CREDITS.md" "%GAME%\Credits.txt" >nul || exit /b 1
rem Everything big is compressed already, so the zip only holds it together.
if exist "%OUT%\Raid Fight Demo.zip" del "%OUT%\Raid Fight Demo.zip"
"%SystemRoot%\System32\tar.exe" -a -c --options zip:compression=store -f "%OUT%\Raid Fight Demo.zip" -C "%OUT%" "Raid Fight" || exit /b 1
echo Done: %OUT%\Raid Fight Demo.zip
exit /b 0
