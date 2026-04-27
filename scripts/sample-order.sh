#!/usr/bin/env bash
set -euo pipefail

CORRELATION_ID="$(cat /proc/sys/kernel/random/uuid 2>/dev/null || uuidgen)"
CORRELATION_ID="${CORRELATION_ID//-/}"

echo "Sending order request with CorrelationId: ${CORRELATION_ID}"

curl -sS -X POST "http://localhost:8080/api/orders" \
  -H "Content-Type: application/json" \
  -H "x-correlation-id: ${CORRELATION_ID}" \
  -d '{
    "userId": "11111111-1111-1111-1111-111111111111",
    "email": "demo@example.com",
    "items": [
      {
        "productId": "22222222-2222-2222-2222-222222222222",
        "name": "Keyboard",
        "quantity": 1,
        "unitPrice": 49.99
      },
      {
        "productId": "33333333-3333-3333-3333-333333333333",
        "name": "Mouse",
        "quantity": 2,
        "unitPrice": 19.50
      }
    ]
  }'

echo
