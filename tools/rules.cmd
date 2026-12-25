@echo off
rem Builds the fight rules (C#) into the library that Unreal loads.
cd /d "%~dp0.."
set "PATH=%ProgramFiles(x86)%\Microsoft Visual Studio\Installer;%PATH%"
dotnet publish bridge -c Release -r win-x64 -p:Native=true -o bridge\out -nologo -v q || exit /b 1
copy /y bridge\out\RaidRules.dll unreal\ThirdParty\RaidRules\ >nul || exit /b 1
copy /y bridge\RaidRules.h unreal\ThirdParty\RaidRules\ >nul || exit /b 1
copy /y bridge\GuildRules.h unreal\ThirdParty\RaidRules\ >nul || exit /b 1
copy /y bridge\PracticeRules.h unreal\ThirdParty\RaidRules\ >nul
