# Instalador de Certificado CRMLight
# Duplo clique para executar - UAC pedirá confirmação automaticamente

# Auto-elevar para administrador se necessário
if (-not ([Security.Principal.WindowsPrincipal] [Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "A solicitar permissões de administrador..." -ForegroundColor Yellow
    Start-Process powershell.exe "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`"" -Verb RunAs
    exit
}

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "   Instalador CRMLight" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
$msixPath = Get-ChildItem "*.msix" -ErrorAction SilentlyContinue | Select-Object -First 1

if (-not $msixPath) {
    Write-Host "❌ ERRO: Nenhum ficheiro .msix encontrado nesta pasta!" -ForegroundColor Red
    Write-Host ""
    Write-Host "Certifique-se que:" -ForegroundColor Yellow
    Write-Host "  1. Este script está na mesma pasta que o ficheiro .msix" -ForegroundColor Yellow
    Write-Host "  2. Extraiu todos os ficheiros do arquivo ZIP" -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Pressione qualquer tecla para fechar..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
    exit 1
}

Write-Host "Encontrado: $($msixPath.Name)" -ForegroundColor Green
Write-Host ""
Write-Host "Passo 1/2: A instalar certificado de segurança..." -ForegroundColor Yellow

try {
    $cert = Get-AuthenticodeSignature $msixPath.FullName | Select-Object -ExpandProperty SignerCertificate
    
    if (-not $cert) {
        Write-Host "❌ ERRO: Não foi possível extrair o certificado!" -ForegroundColor Red
        Write-Host "Pressione qualquer tecla para fechar..." -ForegroundColor Gray
        $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
        exit 1
    }
    
    Import-Certificate -Cert $cert -CertStoreLocation Cert:\LocalMachine\Root | Out-Null
    
    Write-Host "✅ Certificado instalado com sucesso!" -ForegroundColor Green
    Write-Host ""
    Write-Host "Passo 2/2: A abrir instalador CRMLight..." -ForegroundColor Yellow
    Start-Sleep -Seconds 2
    
    # Abrir o MSIX automaticamente
    Start-Process $msixPath.FullName
    
    Write-Host ""
    Write-Host "========================================" -ForegroundColor Green
    Write-Host "  ✅ Concluído!" -ForegroundColor Green
    Write-Host "========================================" -ForegroundColor Green
    Write-Host ""
    Write-Host "O instalador do CRMLight foi aberto." -ForegroundColor Cyan
    Write-Host "Clique em 'Instalar' na janela que apareceu." -ForegroundColor Cyan
    Write-Host ""
    Write-Host "NOTA: Só precisa executar este script UMA VEZ." -ForegroundColor Yellow
    Write-Host "Atualizações futuras não precisam deste passo." -ForegroundColor Yellow
    Write-Host ""
    Write-Host "Pressione qualquer tecla para fechar esta janela..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
}
catch {
    Write-Host "❌ ERRO: Falha ao instalar certificado!" -ForegroundColor Red
    Write-Host $_.Exception.Message -ForegroundColor Red
    Write-Host ""
    Write-Host "Pressione qualquer tecla para fechar..." -ForegroundColor Gray
    $null = $Host.UI.RawUI.ReadKey("NoEcho,IncludeKeyDown")
}
