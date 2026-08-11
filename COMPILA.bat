@echo off
setlocal
cd /d "%~dp0"
where dotnet >nul 2>nul
if errorlevel 1 (
  echo Per compilare installare gratuitamente .NET 8 SDK da:
  echo https://dotnet.microsoft.com/download/dotnet/8.0
  pause
  exit /b 1
)
dotnet build -c Release --no-restore
if errorlevel 1 (
  echo Primo avvio: preparo i componenti locali...
  dotnet restore --ignore-failed-sources
  if errorlevel 1 (
    echo Ripristino non riuscito.
    pause
    exit /b 1
  )
  dotnet build -c Release --no-restore
)
if errorlevel 1 (
  echo Compilazione non riuscita.
  pause
  exit /b 1
)
echo.
echo Programma creato in:
echo bin\Release\net8.0-windows\AnagraficaClientiFornitori.exe
pause
