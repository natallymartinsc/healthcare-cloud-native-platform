#!/usr/bin/env bash
# End-to-end smoke test through the API gateway against a running stack (P1-AC-01, P1-AC-03..05).
# Usage: scripts/smoke-test.sh [gateway-url]   (default http://localhost:8080)
set -euo pipefail
GW="${1:-http://localhost:8080}"
WEB="${WEB_URL:-http://localhost:4200}"
fail() { echo "FAIL: $*" >&2; exit 1; }
json() { python3 -c "import sys,json; print(json.load(sys.stdin)$1)"; }
status() { curl -s -o /dev/null -w '%{http_code}' "$@"; }

echo "1. Gateway readiness reports all dependencies healthy"
ready=$(curl -sf "$GW/health/ready") || fail "gateway not ready"
echo "$ready" | json "['status']" | grep -qx Healthy || fail "readiness: $ready"

echo "2. Register a patient"
mrn="MRN-$(printf '%08d' $((RANDOM * RANDOM % 100000000)))"
patient=$(curl -sf -X POST "$GW/api/v1/patients" -H 'Content-Type: application/json' \
  -d "{\"medicalRecordNumber\":\"$mrn\",\"givenName\":\"Smoke\",\"familyName\":\"Test\",\"birthDate\":\"1985-03-02\",\"sex\":\"Other\"}") \
  || fail "patient registration"
patient_id=$(echo "$patient" | json "['id']")

echo "3. Invalid input is rejected with 400"
[ "$(status -X POST "$GW/api/v1/patients" -H 'Content-Type: application/json' -d '{"medicalRecordNumber":"x"}')" = 400 ] \
  || fail "expected 400"

echo "4. Register a device and assign it"
serial="SMOKE-$(date +%s)-$RANDOM"
device_id=$(curl -sf -X POST "$GW/api/v1/devices" -H 'Content-Type: application/json' \
  -d "{\"serialNumber\":\"$serial\",\"type\":\"PulseOximeter\",\"model\":\"Sim\",\"firmwareVersion\":\"1.0\"}" | json "['id']") \
  || fail "device registration"
curl -sf -X POST "$GW/api/v1/devices/$device_id/assignments" -H 'Content-Type: application/json' \
  -d "{\"patientId\":\"$patient_id\"}" > /dev/null || fail "assignment"

echo "5. Overlapping assignment returns 409"
[ "$(status -X POST "$GW/api/v1/devices/$device_id/assignments" -H 'Content-Type: application/json' \
  -d '{"patientId":"0193f000-0000-7000-8000-000000000001"}')" = 409 ] || fail "expected 409"

echo "6. Device appears under the patient"
curl -sf "$GW/api/v1/devices?patientId=$patient_id" | json "['totalCount']" | grep -qx 1 || fail "patient device lookup"

echo "7. Correlation ID is echoed"
curl -s -D - -o /dev/null -H 'X-Correlation-ID: smoke-123' "$GW/api/v1/patients/$patient_id" | grep -qi '^x-correlation-id: smoke-123' \
  || fail "correlation id"

echo "8. Web app is served and proxies the API"
[ "$(status "$WEB/")" = 200 ] || fail "web root"
[ "$(status "$WEB/patients/$patient_id")" = 200 ] || fail "SPA deep link"
[ "$(status "$WEB/api/v1/patients/$patient_id")" = 200 ] || fail "web -> gateway proxy"

echo "All smoke checks passed."
