@echo off
echo ====================================================================
echo COMPILAZIONE E DISTRIBUZIONE DI PRODUCTION CLIENT (MES SYSTEM)
echo ====================================================================
echo.

:: 1. Esegue lo script helper PowerShell per incrementare la versione in DbConfig.cs ed estrarne i valori
for /f "tokens=1,2 delims=," %%i in ('powershell -ExecutionPolicy Bypass -File IncrementVersion.ps1') do (
    set "NEW_VERSION=%%i"
    set "CLEAN_VERSION=%%j"
)

echo Versione incrementata in DbConfig.cs: %NEW_VERSION%
echo.

:: 2. Compila il file eseguibile autoinstallante (singolo file self-contained)
echo [1/3] Compilazione in corso con dotnet publish per Windows x64...
dotnet publish ProductionClient\ProductionClient.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:AssemblyVersion=%CLEAN_VERSION%.0 -p:FileVersion=%CLEAN_VERSION%.0 -p:ProductVersion=%NEW_VERSION% -p:Version=%CLEAN_VERSION% -p:IncludeSourceRevisionInInformationalVersion=false
if %ERRORLEVEL% neq 0 (
    echo.
    echo [ERRORE] Compilazione fallita!
    exit /b %ERRORLEVEL%
)

:: 3. Copia l'eseguibile nei percorsi di aggiornamento
echo.
echo [2/3] Copia dell'eseguibile compilato nei percorsi di aggiornamento...
set "SOURCE_EXE=ProductionClient\bin\Release\net10.0-windows\win-x64\publish\ProductionClient.exe"

if not exist "%SOURCE_EXE%" (
    echo [ERRORE] File sorgente compilato non trovato: %SOURCE_EXE%
    exit /b 1
)

:: Copia a C:\MES_Update (il percorso principale di aggiornamento locale per la postazione)
if not exist "C:\MES_Update" mkdir "C:\MES_Update"
copy /Y "%SOURCE_EXE%" "C:\MES_Update\ProductionClient.exe"
if %ERRORLEVEL% neq 0 (
    echo [ERRORE] Impossibile copiare il file in C:\MES_Update\ProductionClient.exe! Assicurarsi che l'app operatore sia chiusa.
    exit /b %ERRORLEVEL%
)

:: Copia a Distribuzione_Client (cartella di release nel workspace)
if not exist "Distribuzione_Client" mkdir "Distribuzione_Client"
copy /Y "%SOURCE_EXE%" "Distribuzione_Client\ProductionClient.exe"
if %ERRORLEVEL% neq 0 (
    echo [ERRORE] Impossibile copiare il file in Distribuzione_Client\ProductionClient.exe!
    exit /b %ERRORLEVEL%
)

echo.
echo [3/3] Distribuzione completata con successo!
echo I file aggiornati si trovano in:
echo   - MySystem_Engine\App_Operatori\ProductionClient.exe
echo   - Distribuzione_Client\ProductionClient.exe
echo.
echo L'applicazione e stata compilata con la versione %NEW_VERSION%.
echo.
