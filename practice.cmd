@echo off
rem Opens the training yard: one hero against dummies, spell by spell, and a table of what every class does. Close it with Alt+F4.
start "" "D:\UE_5.9\Engine\Binaries\Win64\UnrealEditor.exe" "%~dp0unreal\RaidFight.uproject" "/Game/Raid/Arena?game=/Script/Raid.PracticeGame" -game -windowed -ResX=1920 -ResY=1080 -nosplash -ExecCmds="DisableAllScreenMessages"
