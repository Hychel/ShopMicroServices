#!/usr/bin/env bash
# Порівняння розміру образу Order.Service: одностадійна vs багатостадійна збірка.
# Запускати з кореня рішення:  bash scripts/compare-sizes.sh
set -euo pipefail

echo ">>> Одностадійна збірка (SDK у фінальному образі)..."
docker build -q -f docker/Dockerfile.single-stage -t shop/order:single .

echo ">>> Багатостадійна збірка (лише ASP.NET Runtime)..."
docker build -q -f Shop.Producer.API/Dockerfile -t shop/order:multi .

echo
echo "================ РОЗМІРИ ОБРАЗІВ ================"
docker images shop/order --format "table {{.Repository}}\t{{.Tag}}\t{{.Size}}"
echo
echo "Базові образи для довідки:"
docker images --format "table {{.Repository}}\t{{.Tag}}\t{{.Size}}" | grep -E "dotnet/(sdk|aspnet)" || true
