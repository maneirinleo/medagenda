#!/usr/bin/env bash
# Teste de fumaca (Linux/CI). Uso: bash scripts/smoke-test.sh [URL_BASE]
set -euo pipefail

BASE_URL="${1:-http://localhost:8080}"
JSON="Content-Type: application/json"

echo "==> Aguardando /health em $BASE_URL"
for i in $(seq 1 30); do
  if curl -fsS "$BASE_URL/health" > /dev/null 2>&1; then
    echo "    saudavel (tentativa $i)"
    break
  fi
  if [ "$i" -eq 30 ]; then
    echo "ERRO: a API nao ficou saudavel a tempo" >&2
    exit 1
  fi
  sleep 2
done

echo "==> Versao em execucao:"
curl -fsS "$BASE_URL/version"; echo

STAMP="$(date +%s)"
PATIENT_ID=$(curl -fsS -X POST "$BASE_URL/api/patients" -H "$JSON" \
  -d "{\"name\":\"Paciente Smoke\",\"email\":\"smoke$STAMP@teste.com\",\"birthDate\":\"1990-05-20\"}" | jq -r .id)
DOCTOR_ID=$(curl -fsS -X POST "$BASE_URL/api/doctors" -H "$JSON" \
  -d "{\"name\":\"Medico Smoke\",\"specialty\":\"Clinica Geral\",\"crm\":\"CRM-S-$STAMP\"}" | jq -r .id)

# Proximo dia util (seg-sex), a partir de 2 dias a frente, as 10:00 UTC
d=2
while [ "$(date -u -d "+$d days" +%u)" -ge 6 ]; do d=$((d + 1)); done
STARTS_AT="$(date -u -d "+$d days" +%Y-%m-%d)T10:00:00Z"

echo "==> Agendando consulta para $STARTS_AT"
curl -fsS -X POST "$BASE_URL/api/appointments" -H "$JSON" \
  -d "{\"patientId\":\"$PATIENT_ID\",\"doctorId\":\"$DOCTOR_ID\",\"startsAt\":\"$STARTS_AT\",\"durationMinutes\":30}"; echo

echo "Smoke test OK"
