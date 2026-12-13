@echo off
cd /d "%~dp0"
dotnet publish Basictrap.csproj -c Release -r win-x64 -p:PublishSingleFile=true --self-contained false -o ready
pause
