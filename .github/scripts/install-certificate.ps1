# Instalador de Certificado CRMLight
# Este script e chamado automaticamente pelo instalar-crm.cmd

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "   Instalador CRMLight" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Get the directory where this script is located
$scriptDir = Split-Path -Parent $MyInvocation.MyCommand.Path
Set-Location $scriptDir

Write-Host "A procurar pacote CRMLight..." -ForegroundColor Yellow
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
    # Extract and install certificate using Windows certutil
    # This is the most reliable method for MSIX packages
    
    Write-Host "  A extrair e instalar certificado..." -ForegroundColor Gray
    
    # Use certutil to directly add the certificate from MSIX to Trusted Root
    # The -addstore command extracts the cert from the signed file and adds it to the store
    $result = certutil -addstore -f "Root" $msixPath.FullName 2>&1
    
    if ($LASTEXITCODE -eq 0) {
        Write-Host "✅ Certificado instalado com sucesso!" -ForegroundColor Green
    } else {
        # If direct install fails, try extracting cert first
        Write-Host "  Método alternativo..." -ForegroundColor Gray
        
        # Create temp file for certificate
        $tempCert = Join-Path $env:TEMP "CRMLight_Cert_$(Get-Random).cer"
        
        # Extract certificate from MSIX
        certutil -dump $msixPath.FullName > $null
        
        # Try to get signature certificate another way
        Add-Type -AssemblyName System.IO.Compression.FileSystem
        $zip = [System.IO.Compression.ZipFile]::OpenRead($msixPath.FullName)
        $sigEntry = $zip.Entries | Where-Object { $_.Name -eq 'AppxSignature.p7x' } | Select-Object -First 1
        
        if ($sigEntry) {
            $sigPath = Join-Path $env:TEMP "sig_$(Get-Random).p7x"
            [System.IO.Compression.ZipFileExtensions]::ExtractToFile($sigEntry, $sigPath, $true)
            $zip.Dispose()
            
            # Import the signature file
            certutil -addstore "Root" $sigPath | Out-Null
            
            if ($LASTEXITCODE -eq 0) {
                Write-Host "✅ Certificado instalado com sucesso!" -ForegroundColor Green
            } else {
                throw "Não foi possível instalar o certificado"
            }
            
            Remove-Item $sigPath -Force -ErrorAction SilentlyContinue
        } else {
            $zip.Dispose()
            throw "Certificado não encontrado no pacote MSIX"
        }
    }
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
