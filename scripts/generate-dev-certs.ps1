$ErrorActionPreference = 'Stop'
if (-not (Get-Command openssl -ErrorAction SilentlyContinue)) {
    throw 'OpenSSL is required. Install OpenSSL or use Git for Windows OpenSSL binaries and reopen PowerShell.'
}
New-Item -ItemType Directory -Force -Path '.\certs' | Out-Null
$caKey = '.\certs\ecoride-dev-ca.key'
$caCert = '.\certs\ecoride-dev-ca.crt'
$serverKey = '.\certs\fleet-analytics.key'
$serverCsr = '.\certs\fleet-analytics.csr'
$serverCert = '.\certs\fleet-analytics.crt'
$ext = '.\certs\fleet-analytics.ext'
$pfx = '.\certs\ecoride.pfx'
if ((Test-Path $caKey) -or (Test-Path $caCert) -or (Test-Path $serverKey) -or (Test-Path $pfx)) {
    throw 'Certificate files already exist. Back them up/remove them intentionally before regenerating.'
}
openssl genrsa -out $caKey 4096
# Create the CA with explicit extensions.
@'
[req]
distinguished_name=dn
x509_extensions=v3_ca
prompt=no
[dn]
CN=EcoRide Local Development CA
[v3_ca]
basicConstraints=critical,CA:TRUE
keyUsage=critical,keyCertSign,cRLSign
subjectKeyIdentifier=hash
'@ | Set-Content -Encoding ascii '.\certs\ca.cnf'
openssl req -x509 -new -nodes -key $caKey -sha256 -days 825 -out $caCert -config '.\certs\ca.cnf'
openssl genrsa -out $serverKey 2048
openssl req -new -key $serverKey -out $serverCsr -subj '/CN=fleet-analytics'
@'
subjectAltName=DNS:fleet-analytics,DNS:localhost,IP:127.0.0.1
basicConstraints=CA:FALSE
keyUsage=digitalSignature,keyEncipherment
extendedKeyUsage=serverAuth
'@ | Set-Content -Encoding ascii $ext
openssl x509 -req -in $serverCsr -CA $caCert -CAkey $caKey -CAcreateserial -out $serverCert -days 397 -sha256 -extfile $ext
$certPassword = Read-Host 'Enter a strong PFX password for ECORIDE_CERT_PASSWORD' -AsSecureString
$bstr = [Runtime.InteropServices.Marshal]::SecureStringToBSTR($certPassword)
try { $plain = [Runtime.InteropServices.Marshal]::PtrToStringBSTR($bstr) } finally { [Runtime.InteropServices.Marshal]::ZeroFreeBSTR($bstr) }
openssl pkcs12 -export -out $pfx -inkey $serverKey -in $serverCert -certfile $caCert -passout "pass:$plain"
$plain = $null
Write-Host 'Generated CA and server certificate. Add certs/ecoride-dev-ca.crt to EcoRide.Api Docker image trust store.'
Write-Host 'Set ECORIDE_CERT_PASSWORD in .env to the password you entered.'
