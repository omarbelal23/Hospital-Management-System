$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$client = Join-Path $root 'Hospital.Client'
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$demoServer = if ($env:MEDICORE_DEMO_SERVER) { $env:MEDICORE_DEMO_SERVER } else { 'localhost\MSSQLSERVER02' }
$env:MEDICORE_DEMO_CONNECTION = "Server=$demoServer;Database=MediCoreDemo_e2e;Integrated Security=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
$env:MEDICORE_DEMO_RESET_CONFIRM = 'DELETE-MEDICORE-DEMO-DATABASE'
$demoPassword = [Convert]::ToBase64String([Security.Cryptography.RandomNumberGenerator]::GetBytes(24)) + 'a1'
$env:MEDICORE_DEMO_PASSWORD = $demoPassword
$env:MEDICORE_E2E_PASSWORD = $demoPassword
try {
    dotnet run --project (Join-Path $root 'Hospital.DemoSeeder') -c Release -- reset
    if ($LASTEXITCODE -ne 0) { throw 'Safe local demo database reset failed.' }
    Remove-Item Env:MEDICORE_DEMO_RESET_CONFIRM
    npm --prefix $client run test:e2e
    if ($LASTEXITCODE -ne 0) { throw 'MediCore browser E2E tests failed.' }
}
finally {
    Remove-Item Env:ASPNETCORE_ENVIRONMENT, Env:MEDICORE_DEMO_CONNECTION, Env:MEDICORE_DEMO_RESET_CONFIRM, Env:MEDICORE_DEMO_PASSWORD, Env:MEDICORE_E2E_PASSWORD -ErrorAction SilentlyContinue
}
