@echo off
:: Instalador CRMLight - Duplo clique para instalar
:: Isto vai pedir permissoes de administrador

:: Auto-elevar para administrador
net session >nul 2>&1
if %errorLevel% neq 0 (
    echo Solicitando permissoes de administrador...
    powershell -NoProfile -Command "Start-Process '%~f0' -Verb RunAs"
    exit /b
)

:: Executar o script PowerShell com bypass da politica de execucao
powershell.exe -NoProfile -ExecutionPolicy Bypass -File "%~dp0install-certificate.ps1"

pause
