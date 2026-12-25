@echo off
setlocal
for %%R in ("%~dp0..") do set ROOT=%%~fR
rem Packs the whole game into unreal\Packed. Only needed when levels, materials or models change. Takes long the first time.
rem For a change in the code, tools\update.cmd is enough.
rem The editor does the packing, and what has to go along is in our code (Raid.cpp, SpellFx.cpp). So it needs the newest code too.
call "D:\UE_5.9\Engine\Build\BatchFiles\Build.bat" RaidFightEditor Win64 Development "%ROOT%\unreal\RaidFight.uproject" -WaitMutex -NoHotReloadFromIDE || exit /b 1
call "D:\UE_5.9\Engine\Build\BatchFiles\RunUAT.bat" BuildCookRun -project="%ROOT%\unreal\RaidFight.uproject" -noP4 -platform=Win64 -clientconfig=Development -build -cook -stage -pak -iostore -nodebuginfo -skipbuildeditor -unattended -utf8output || exit /b 1
if exist "%ROOT%\unreal\Packed.old" rmdir /s /q "%ROOT%\unreal\Packed.old"
if exist "%ROOT%\unreal\Packed" ren "%ROOT%\unreal\Packed" Packed.old || (echo The game is still open. Close it and run this again. & exit /b 1)
move "%ROOT%\unreal\Saved\StagedBuilds\Windows" "%ROOT%\unreal\Packed" || exit /b 1
if exist "%ROOT%\unreal\Packed.old" rmdir /s /q "%ROOT%\unreal\Packed.old"
call "%~dp0version.cmd"
>"%ROOT%\unreal\Packed\version.txt" echo %VERSION%
