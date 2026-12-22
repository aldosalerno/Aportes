#!/bin/bash
set -e
cd "$(dirname "$0")"

if [ -f docker-compose.yml ]; then
  :
else
  echo "Falta docker-compose.yml en $(pwd)." >&2
  exit 2
fi

chmod 600 .env.aportes 2>/dev/null || true

if [ ! -s .env.aportes ]; then
  echo "Falta .env.aportes (conexiones GlobalDB/Afiliaciones/Dgi/Web)." >&2
  exit 3
fi

if ! docker volume inspect rubend_storage_keys >/dev/null 2>&1; then
  echo "Falta el volumen Docker rubend_storage_keys (SSO / DataProtection)." >&2
  echo "Debe existir porque lo usan Deuda Filiales y Compensacion." >&2
  exit 5
fi

if grep -q '^PathBase=' .env.aportes; then
  sed -i 's|^PathBase=.*|PathBase=/Aportes|' .env.aportes
else
  printf '\nPathBase=/Aportes\n' >> .env.aportes
fi

if grep -q '^ASPNETCORE_ENVIRONMENT=' .env.aportes; then
  sed -i 's|^ASPNETCORE_ENVIRONMENT=.*|ASPNETCORE_ENVIRONMENT=Production|' .env.aportes
else
  printf '\nASPNETCORE_ENVIRONMENT=Production\n' >> .env.aportes
fi

# Imagen anterior de Aportes, para borrarla al final. Solo la propia, por nombre:
# nada de "docker image prune" (es global y alcanza imágenes de otros).
IMAGEN_ANTERIOR=$(docker image inspect -f '{{.Id}}' sistemas-aportes:latest 2>/dev/null || true)

if [ "$1" = "activar-solo" ]; then
  if ! docker image inspect sistemas-aportes:latest >/dev/null 2>&1; then
    docker load -i sistemas-aportes.tar
  fi
else
  docker load -i sistemas-aportes.tar
fi

rm -f sistemas-aportes.tar
docker compose -f docker-compose.yml up -d --force-recreate
docker compose -f docker-compose.yml ps

IMAGEN_NUEVA=$(docker image inspect -f '{{.Id}}' sistemas-aportes:latest 2>/dev/null || true)
if [ -n "$IMAGEN_ANTERIOR" ] && [ "$IMAGEN_ANTERIOR" != "$IMAGEN_NUEVA" ]; then
  docker image rm "$IMAGEN_ANTERIOR" >/dev/null 2>&1 || true
fi
