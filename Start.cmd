@echo off
cd /d "%~dp0"
echo Pasi te shfaqet "Now listening", hap http://localhost:5188
dotnet run --project Web --no-launch-profile --urls http://localhost:5188
pause
