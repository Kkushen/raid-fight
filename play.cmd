@echo off
rem Starts the game: the packed one in unreal\Packed, with the guild and settings in unreal\Saved. Close it with Alt+F4.
rem For testing it takes a level and switches, see AGENTS.md:  play.cmd /Game/Raid/Arena -FightBoss=ashka -FightSize=5
rem How it fills the screen is in the settings. With -windowed -ResX=1920 -ResY=1080 it is a window of that size, whatever they say.
setlocal
set GAME=%~dp0unreal\Packed\RaidFight\Binaries\Win64\RaidFight.exe
if not exist "%GAME%" (
	echo The game is not packed yet, so there is nothing to start. Ask Claude to pack it.
	echo Or run tools\rules.cmd and then tools\pack.cmd. That takes about half an hour.
	pause
	exit /b 1
)
call "%~dp0tools\version.cmd"
set PACKED=
if exist "%~dp0unreal\Packed\version.txt" set /p PACKED=<"%~dp0unreal\Packed\version.txt"
if defined VERSION if not "%VERSION%"=="%PACKED%" (
	echo This game is a little older than the code. Newer changes are not in it yet: ask Claude to run the update.
	echo Starting it anyway.
	timeout /t 5 >nul
)
set LEVEL=
if "%~1"=="" set LEVEL=/Game/Raid/Lounge
start "" "%GAME%" %LEVEL% %* -ExecCmds="DisableAllScreenMessages" -UserDir="%~dp0unreal/" -GameUserSettingsINI="%~dp0unreal\Saved\Config\WindowsEditor\GameUserSettings.ini" -handleensurepercent=0
