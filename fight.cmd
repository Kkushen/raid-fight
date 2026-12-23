@echo off
rem Starts a fight in Unreal: the first boss, for 5. Close it with Alt+F4.
rem Another boss or size:  fight.cmd ysolde 10     (bosses: brannoch morvane ysolde gravemaw voltharax)
set BOSS=%1
if "%BOSS%"=="" set BOSS=brannoch
set SIZE=%2
if "%SIZE%"=="" if "%BOSS%"=="brannoch" set SIZE=5
if "%SIZE%"=="" set SIZE=20
start "" "D:\UE_5.9\Engine\Binaries\Win64\UnrealEditor.exe" "%~dp0unreal\RaidFight.uproject" /Game/Raid/Arena -game -windowed -ResX=1920 -ResY=1080 -nosplash -FightGuild -FightBoss=%BOSS% -FightSize=%SIZE% -ExecCmds="DisableAllScreenMessages"
