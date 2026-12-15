# Teste de fumaca (Windows). Uso: .\scripts\smoke-test.ps1 [URL_BASE]
param([string]$BaseUrl = "http://localhost:8080")
$ErrorActionPreference = "Stop"

Write-Host "==> Aguardando /health em $BaseUrl"
$ok = $false
for ($i = 1; $i -le 30; $i++) {
    try { Invoke-RestMethod "$BaseUrl/health" | Out-Null; $ok = $true; break } catch { Start-Sleep -Seconds 2 }
}
if (-not $ok) { throw "A API nao ficou saudavel a tempo" }

Write-Host "==> Versao em execucao:"
Invoke-RestMethod "$BaseUrl/version" | ConvertTo-Json

$stamp = [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
$patient = Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/patients" -ContentType "application/json" `
    -Body (@{ name = "Paciente Smoke"; email = "smoke$stamp@teste.com"; birthDate = "1990-05-20" } | ConvertTo-Json)
$doctor = Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/doctors" -ContentType "application/json" `
    -Body (@{ name = "Medico Smoke"; specialty = "Clinica Geral"; crm = "CRM-S-$stamp" } | ConvertTo-Json)

$day = (Get-Date).ToUniversalTime().Date.AddDays(2)
while ($day.DayOfWeek -eq "Saturday" -or $day.DayOfWeek -eq "Sunday") { $day = $day.AddDays(1) }
$startsAt = $day.ToString("yyyy-MM-dd") + "T10:00:00Z"

Write-Host "==> Agendando consulta para $startsAt"
Invoke-RestMethod -Method Post -Uri "$BaseUrl/api/appointments" -ContentType "application/json" `
    -Body (@{ patientId = $patient.id; doctorId = $doctor.id; startsAt = $startsAt; durationMinutes = 30 } | ConvertTo-Json) |
    ConvertTo-Json

Write-Host "Smoke test OK"
