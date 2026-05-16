@echo off
echo ========================================================
echo           AVVIO SISTEMA MES PRODUZIONE
echo ========================================================
echo.

echo 1. Avvio della Dashboard Amministratore (Web)...
start "Dashboard Admin" cmd /k "cd DashboardAdmin && dotnet run"

echo.
echo Attendo 3 secondi per assicurarmi che il server sia pronto...
timeout /t 3 /nobreak >nul

echo.
echo 2. Avvio del Client Operatore (WinForms)...
start "Client Operatore" cmd /k "cd ProductionClient && dotnet run"

echo.
echo ========================================================
echo Tutti i sistemi sono stati lanciati con successo!
echo Per accedere alla Dashboard dal browser, vai su:
echo http://localhost:5210
echo.
echo Puoi chiudere questa finestra.
echo ========================================================
pause
