// Starts the same AppHost as `dotnet run`, but without the Aspire CLI, which would ask to trust a certificate.
import { spawn, spawnSync } from 'node:child_process'
import { fileURLToPath } from 'node:url'

const appHost = fileURLToPath(
    new URL('../src/Ragtime.AppHost', import.meta.url),
)
const build = spawnSync('dotnet', ['build', appHost], { stdio: 'inherit' })
if (build.status !== 0) process.exit(build.status ?? 1)

const app = spawn('dotnet', ['bin/Debug/net10.0/Ragtime.AppHost.dll'], {
    cwd: appHost,
    stdio: 'inherit',
    env: {
        ...process.env,
        ASPNETCORE_ENVIRONMENT: 'Development',
        DOTNET_ENVIRONMENT: 'Development',
        ASPNETCORE_URLS: 'http://localhost:15180',
        ASPIRE_ALLOW_UNSECURED_TRANSPORT: 'true',
        ASPIRE_DASHBOARD_OTLP_ENDPOINT_URL: 'http://localhost:19180',
        ASPIRE_RESOURCE_SERVICE_ENDPOINT_URL: 'http://localhost:20180',
    },
})

for (const signal of ['SIGINT', 'SIGTERM'])
    process.on(signal, () => app.kill(signal))
app.on('exit', (code) => process.exit(code ?? 0))
