@echo off
rem Starts the packed game if there is one, otherwise the unpacked one, which takes longer. Used by the other scripts: game.cmd <level> <more>
set SAVED=%~dp0unreal\Saved
set MORE=-windowed -ResX=1920 -ResY=1080 -ExecCmds="DisableAllScreenMessages"
if exist "%~dp0unreal\Packed\RaidFight\Binaries\Win64\RaidFight.exe" (
	start "" "%~dp0unreal\Packed\RaidFight\Binaries\Win64\RaidFight.exe" %* %MORE% -UserDir="%~dp0unreal/" -GameUserSettingsINI="%SAVED%\Config\WindowsEditor\GameUserSettings.ini" -handleensurepercent=0
) else (
	start "" "D:\UE_5.9\Engine\Binaries\Win64\UnrealEditor.exe" "%~dp0unreal\RaidFight.uproject" %* -game %MORE%
)
