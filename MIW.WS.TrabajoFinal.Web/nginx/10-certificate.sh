#!/bin/sh
# Nginx necesita el certificado en PEM: se extrae del .pfx montado en /certificate.pfx.
set -e
mkdir -p /etc/nginx/certs
openssl pkcs12 -in /certificate.pfx -passin env:CERTIFICATE_PASSWORD -nocerts -nodes -out /etc/nginx/certs/key.pem
openssl pkcs12 -in /certificate.pfx -passin env:CERTIFICATE_PASSWORD -clcerts -nokeys -out /etc/nginx/certs/cert.pem
chmod 600 /etc/nginx/certs/key.pem
