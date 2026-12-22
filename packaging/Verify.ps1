$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
$cert = [Security.Cryptography.X509Certificates.X509Certificate2]::new((Resolve-Path Steriodeck.cer).Path)
$key = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPublicKey($cert)
$content = [IO.File]::ReadAllBytes("$PSScriptRoot\SHA256SUMS.txt")
$sig = [IO.File]::ReadAllBytes("$PSScriptRoot\SHA256SUMS.sig")
if (!$key.VerifyData($content,$sig,[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)) { throw "Invalid manifest signature" }
Write-Output "Self-signed certificate SHA-256 $((Get-FileHash Steriodeck.cer).Hash)"
foreach ($line in Get-Content SHA256SUMS.txt) {
    $hash,$file = $line -split '  ',2
    if ($file -notmatch '^[A-Za-z0-9._-]+$' -or (Get-FileHash -LiteralPath $file).Hash -ne $hash) { throw "File mismatch $file" }
    Write-Output "Verified $file"
}
Write-Output 'This confirms file integrity against this certificate. It does not establish Windows publisher trust.'
