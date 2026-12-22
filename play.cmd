@echo off
rem Builds and starts the game.
cd /d "%~dp0game"
dotnet build RaidFight.csproj -v q -nologo || (pause & exit /b 1)
start "" "%USERPROFILE%\Godot\Godot_v4.7-stable_mono_win64\Godot_v4.7-stable_mono_win64.exe" --path .
