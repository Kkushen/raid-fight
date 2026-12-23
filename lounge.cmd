@echo off
rem Opens the guild lounge in Unreal. The war table (B) leads into a fight. Close it with Alt+F4.
start "" "D:\UE_5.9\Engine\Binaries\Win64\UnrealEditor.exe" "%~dp0unreal\RaidFight.uproject" /Game/Raid/Lounge -game -windowed -ResX=1920 -ResY=1080 -nosplash -ExecCmds="DisableAllScreenMessages"
