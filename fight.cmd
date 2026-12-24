@echo off
rem Starts a fight in Unreal: the first boss, for 5. Close it with Alt+F4.
rem Another boss or size:  fight.cmd ysolde 10     (for 5: brannoch ashka gorrum nettle ordane lisbeth brothers osric edric halvard, for a raid: morvane ysolde gravemaw voltharax)
set BOSS=%1
if "%BOSS%"=="" set BOSS=brannoch
set SIZE=%2
for %%B in (morvane ysolde gravemaw voltharax) do if "%SIZE%"=="" if "%BOSS%"=="%%B" set SIZE=20
if "%SIZE%"=="" set SIZE=5
call "%~dp0game.cmd" /Game/Raid/Arena -FightGuild -FightBoss=%BOSS% -FightSize=%SIZE%
