#Requires -RunAsAdministrator
# Allow physical phones on the same LAN to reach the local MPOS API.
New-NetFirewallRule -DisplayName 'MPOS API 5150' -Direction Inbound -Protocol TCP -LocalPort 5150 -Action Allow -Profile Any -ErrorAction SilentlyContinue |
  Out-Null

if (-not (Get-NetFirewallRule -DisplayName 'MPOS API 5150' -ErrorAction SilentlyContinue)) {
  New-NetFirewallRule -DisplayName 'MPOS API 5150' -Direction Inbound -Protocol TCP -LocalPort 5150 -Action Allow -Profile Any | Out-Null
}

Get-NetFirewallRule -DisplayName 'MPOS API 5150' |
  Format-Table DisplayName, Enabled, Direction, Action -AutoSize

Write-Host 'Done. Restart the API (dotnet run --project src/MposApi.Api --launch-profile http),'
Write-Host 'then open http://<your-lan-ip>:5150/api/v1/dev/seed-info on the phone browser.'
