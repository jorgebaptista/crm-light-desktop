# GitHub Release Setup Guide

This guide explains how to set up automated MSIX releases for CRMLight.

## Prerequisites

- Windows 10/11 with Developer Mode enabled
- PowerShell 5.1 or later
- .NET SDK 9.0 or later
- A code signing certificate (self-signed or trusted CA)

## Quick Setup

### 1. Generate Self-Signed Certificate

For development/testing, create a self-signed certificate:

```powershell
# Run in PowerShell as Administrator
$cert = New-SelfSignedCertificate `
    -Subject "CN=Cool Runners Loule CRM" `
    -Type CodeSigning `
    -CertStoreLocation "Cert:\CurrentUser\My" `
    -NotAfter (Get-Date).AddYears(3)

# Get the thumbprint (you'll need this)
$thumbprint = $cert.Thumbprint
Write-Host "Certificate Thumbprint: $thumbprint"

# Export to PFX
$password = ConvertTo-SecureString -String "YourPassword123" -Force -AsPlainText
Export-PfxCertificate -Cert "Cert:\CurrentUser\My\$thumbprint" -FilePath ".\GitHubActions.pfx" -Password $password

# Convert to Base64
$pfxBytes = [System.IO.File]::ReadAllBytes(".\GitHubActions.pfx")
$base64 = [System.Convert]::ToBase64String($pfxBytes)
Write-Host "`nBase64 Certificate (for GitHub secret):"
Write-Host $base64

# Clean up
Remove-Item ".\GitHubActions.pfx"
```

### 2. Configure GitHub Secrets

Go to your repository → Settings → Secrets and variables → Actions → New repository secret:

#### Required Secrets

1. **`BASE64_ENCODED_PFX`**
   - The Base64-encoded certificate from step 1
   - Used to sign the MSIX package

2. **`CERTIFICATE_THUMBPRINT`**
   - The thumbprint displayed in step 1
   - Example: `A1B2C3D4E5F6G7H8I9J0K1L2M3N4O5P6Q7R8S9T0`

#### Optional Secrets

3. **`PFX_PASSWORD`** (optional)
   - Only needed if your certificate has a password
   - For self-signed certs, you can use an empty password

4. **OAuth Secrets** (for Google Drive sync):
   - `CRMLIGHT_GOOGLE_CLIENT_ID`
   - `CRMLIGHT_GOOGLE_CLIENT_SECRET`
   - `CRMLIGHT_GOOGLE_REDIRECT_URI`

### 3. Verify Setup

1. Make a test commit to `main` branch with a conventional commit message:
   ```bash
   git commit -m "fix: test release workflow"
   git push origin main
   ```

2. Check GitHub Actions tab for the workflow run
3. If successful, a new release will be created with the MSIX package

## How It Works

The release workflow uses the **thumbprint approach** (production best practice):

1. **Certificate Import**: Decodes the Base64 PFX and imports it to Windows certificate store using `certutil`
2. **Build with Signing**: `dotnet publish` signs the MSIX during build using the certificate thumbprint
3. **Cleanup**: Removes the temporary certificate file

This approach is used by production MAUI apps like [SilentNotes](https://github.com/martinstoeckli/SilentNotes) and is more reliable than signing with SignTool separately.

## Semantic Versioning

The workflow automatically calculates the version based on your merge commit message:

- `feat:` → **Minor** version bump (1.0.0 → 1.1.0)
- `fix:`, `docs:`, `style:`, etc. → **Patch** version bump (1.0.0 → 1.0.1)
- `feat!:`, `fix!:` or `BREAKING CHANGE:` → **Major** version bump (1.0.0 → 2.0.0)

### Examples

```bash
# Patch bump (bug fixes, small improvements)
git commit -m "fix: correct quota calculation"

# Minor bump (new features)
git commit -m "feat: add export to Excel"

# Major bump (breaking changes)
git commit -m "feat!: redesign database schema"
```

## Troubleshooting

### Build fails with "Certificate not found"

**Cause**: Certificate thumbprint doesn't match installed certificate

**Solution**:
1. Verify thumbprint matches exactly (no spaces)
2. Ensure `BASE64_ENCODED_PFX` secret is correct
3. Check certificate import step succeeded

### Build succeeds but package is unsigned

**Cause**: Missing `CERTIFICATE_THUMBPRINT` secret

**Solution**: Add the thumbprint secret (see step 2 above)

### "SignerHashNotFound" error

**Cause**: Certificate doesn't support code signing

**Solution**: Recreate certificate with `-Type CodeSigning` parameter

### Release created but no GitHub release appears

**Cause**: Missing `contents: write` permission

**Solution**: Permission is already set in workflow, check repository settings

## Production Certificate

For production releases distributed to users:

1. **Purchase a code signing certificate** from a trusted CA (DigiCert, GlobalSign, etc.)
2. Export to PFX format with password protection
3. Update GitHub secrets with the new certificate
4. Users won't see security warnings during installation

### Recommended Providers

- **DigiCert**: Industry standard, Windows SmartScreen friendly
- **GlobalSign**: Good alternative with competitive pricing
- **Sectigo**: Budget-friendly option

Cost: ~$200-500/year

## Security Best Practices

✅ **Do:**
- Use strong passwords for certificate export
- Rotate certificates before expiration
- Store production certificates in secure vault (Azure Key Vault, etc.)
- Use different certificates for dev/staging/production

❌ **Don't:**
- Commit certificates to git
- Share certificate passwords via email/chat
- Use expired certificates
- Reuse certificates across projects

## Manual Release

To create a release manually with a specific version:

1. Go to Actions tab
2. Select "Release" workflow
3. Click "Run workflow"
4. Enter version (e.g., `1.2.3`)
5. Click "Run workflow"

This bypasses semantic versioning and uses your specified version.

## Additional Resources

- [Semantic Versioning Specification](https://semver.org/)
- [Conventional Commits](https://www.conventionalcommits.org/)
- [MSIX Packaging Overview](https://learn.microsoft.com/windows/msix/overview)
- [Code Signing Best Practices](https://learn.microsoft.com/windows/msix/package/signing-package-overview)
