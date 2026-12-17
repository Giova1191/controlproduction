@echo off
echo Pulizia processi in corso...
taskkill /F /IM ProductionClient.exe /T 2>nul
taskkill /F /IM dotnet.exe /T 2>nul
timeout /t 2 /nobreak >nul

echo Avvio Dashboard Admin...
start /B dotnet run --project DashboardAdmin/DashboardAdmin.csproj --urls "http://localhost:5210"

echo Avvio Client Produzione...
start "" dotnet run --project ProductionClient/ProductionClient.csproj

echo Apertura Dashboard nel browser...
timeout /t 5 /nobreak >nul
start http://localhost:5210

echo Sistema MES avviato con successo!
