# Docker Compose: TLS interno de gRPC

Compose mantiene HTTPS/HTTP2 entre `trip-api` y `fleet-analytics`. No se debe desactivar la validación del certificado.

Antes de ejecutar Compose:
1. Crear una CA local de desarrollo y un certificado de servidor con SAN `DNS:fleet-analytics` y `DNS:localhost`.
2. Exportar el certificado/clave del servidor a `certs/ecoride.pfx` protegido por `ECORIDE_CERT_PASSWORD`.
3. Instalar el certificado público de la CA en la imagen de `trip-api` (`/usr/local/share/ca-certificates/ecoride-dev-ca.crt`) y ejecutar `update-ca-certificates` durante el build.
4. Mantener la clave privada fuera de Git y no reutilizar certificados de producción.

El certificado PFX anterior fue retirado del paquete. No se debe crear un certificado autofirmado sin SAN ni volver a aceptar cualquier certificado mediante `DangerousAcceptAnyServerCertificateValidator`.

## Variables
Copiar `.env.example` a `.env` y sustituir todos los valores de ejemplo por secretos aleatorios. Para habilitar IA, configurar `AI_API_KEY`.
