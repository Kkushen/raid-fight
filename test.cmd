@echo off
rem Starts the game with a test guild that can go to a raid boss at once. Your own guild and settings are not touched.
rem   test.cmd           asks which one
rem   test.cmd hedda     starts that one, test.cmd hedda new  from the beginning again
rem The guilds are made by:  dotnet run --project tools/playtest -c Release -- testguild
setlocal
set FROM=%~dp0tools\testguild
set TO=%~dp0unreal\Saved\TestGuild
set OWN=%~dp0unreal\Saved\Config\WindowsEditor\GameUserSettings.ini
set WHO=%~1
if defined WHO goto start
echo Which guild do you want to play? Your own guild stays as it is.
echo.
echo   1  Torrick      raid of 10, as strong as he expects
echo   2  Hedda        raid of 10, as strong as she expects
echo   3  Barrow       raid of 10, as strong as he expects
echo   4  Skerry       raid of 10, as strong as she expects
echo   5  Great Hall   raid of 20, very strong, heroic and mythic fights open too
echo   6  Put all five back to the beginning
echo.
choice /c 123456 /n /m "Press a number: "
if errorlevel 6 goto reset
if errorlevel 5 set WHO=great-hall& goto start
if errorlevel 4 set WHO=skerry& goto start
if errorlevel 3 set WHO=barrow& goto start
if errorlevel 2 set WHO=hedda& goto start
if errorlevel 1 set WHO=torrick& goto start
exit /b 1

:reset
for %%F in ("%FROM%\*.json") do if exist "%TO%\%%~nxF" del "%TO%\%%~nxF"
echo Done.
"%~f0"

:start
if not exist "%FROM%\%WHO%.json" (
	echo There is no test guild "%WHO%". There are: torrick, hedda, barrow, skerry, great-hall
	exit /b 1
)
if not exist "%TO%" mkdir "%TO%"
if /i "%~2"=="new" if exist "%TO%\%WHO%.json" del "%TO%\%WHO%.json"
if not exist "%TO%\%WHO%.json" copy /y "%FROM%\%WHO%.json" "%TO%\" >nul
rem Where people wait for a boss is kept in the settings, so they are a copy too.
if exist "%OWN%" copy /y "%OWN%" "%TO%\GameUserSettings.ini" >nul
call "%~dp0play.cmd" /Game/Raid/Lounge -Guild="%TO%\%WHO%.json" -GameUserSettingsINI="%TO%\GameUserSettings.ini"
