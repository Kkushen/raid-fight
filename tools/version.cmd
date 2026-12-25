@echo off
rem Sets VERSION to what identifies the code the game is made of, or to nothing without git. Used by play.cmd, update.cmd and pack.cmd.
set VERSION=
for %%F in (sim bridge unreal/Source unreal/Interface) do for /f %%H in ('git -C "%~dp0.." rev-parse "HEAD:%%F" 2^>nul') do call set VERSION=%%VERSION%%%%H
