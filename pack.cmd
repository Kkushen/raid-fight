@echo off
rem Packs the whole game into unreal\Packed. Only needed when levels, materials or models change. Takes long the first time.
rem For a change in the code, update.cmd is enough.
call "D:\UE_5.9\Engine\Build\BatchFiles\RunUAT.bat" BuildCookRun -project="%~dp0unreal\RaidFight.uproject" -noP4 -platform=Win64 -clientconfig=Development -build -cook -stage -pak -iostore -nodebuginfo -skipbuildeditor -unattended -utf8output || exit /b 1
if exist "%~dp0unreal\Packed.old" rmdir /s /q "%~dp0unreal\Packed.old"
if exist "%~dp0unreal\Packed" ren "%~dp0unreal\Packed" Packed.old || (echo The game is still open. Close it and run this again. & exit /b 1)
move "%~dp0unreal\Saved\StagedBuilds\Windows" "%~dp0unreal\Packed" || exit /b 1
if exist "%~dp0unreal\Packed.old" rmdir /s /q "%~dp0unreal\Packed.old"
