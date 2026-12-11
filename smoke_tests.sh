#!/bin/bash
BASE=${1:-http://localhost:5026}
echo "Smoke tests against $BASE"
set -e
echo "1. Register..."
curl -s -X POST "$BASE/api/auth/register" -H "Content-Type: application/json" \
  -d '{"email":"smoke@test.com","password":"password123"}' | head -c 200
echo
echo "2. Login..."
TOKEN=$(curl -s -X POST "$BASE/api/auth/login" -H "Content-Type: application/json" \
  -d '{"email":"smoke@test.com","password":"password123"}' | python3 -c "import sys,json; print(json.load(sys.stdin).get('token',''))")
echo "Token obtained: ${TOKEN:0:20}..."
echo "3. Create subscription..."
curl -s -X POST "$BASE/api/subscriptions" -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"serviceName":"SmokeTest","price":99.99,"currency":"RUB","billingPeriod":"monthly","nextPaymentDate":"2026-12-20","isActive":true}' | head -c 300
echo
echo "4. Analytics..."
curl -s "$BASE/api/analytics/expenses" -H "Authorization: Bearer $TOKEN"
echo
echo "Smoke tests finished."
