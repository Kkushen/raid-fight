@echo off
rem How much damage and healing each class does against dummies. One class in detail:  balance.cmd ranger
dotnet run --project "%~dp0tools\balance" -c Release -v q -- %*
pause
