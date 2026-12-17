# appstate-sample

Sample one-page **Tasks** app (ASP.NET Core Blazor + MudBlazor + Postgres) for trying [appstate](../appstate) save/load.

## Run the app

```powershell
docker compose up -d
dotnet run --project src/TasksApp --urls "http://0.0.0.0:5055;http://[::]:5055"
```

Open http://127.0.0.1:5055

Postgres: `localhost:5432`, user/password `app`, database `appstate`.

Schema and seed load the first time the volume is created. Reset:

```powershell
docker compose down -v
docker compose up -d
```

## Use appstate against this sample

Pack the sibling `appstate` tool, then in this folder:

```powershell
dotnet tool restore
dotnet appstate save
dotnet appstate load
```

Connection string: `appstate.json` (override with `DATABASE_URL`).

## Fixture + Playwright

`fixtures/baseline` is a committed **pg_dump custom-format** snapshot (~3 KB binary).

Playwright loads it through the **AppState NuGet package** (not the CLI tool):

1. Pack the sibling library: `dotnet pack ../appstate/src/AppState -o ../appstate/nupkg`
2. `NuGet.config` points at `../appstate/nupkg`
3. `e2e/LoadFixture` has `PackageReference Include="AppState"` and calls `AppState.LoadAsync("fixtures/baseline")`
4. `e2e/global-setup.ts` runs `dotnet run --project e2e/LoadFixture`

```powershell
docker compose up -d
dotnet pack ..\appstate\src\AppState -o ..\appstate\nupkg
npm install
npx playwright install chromium
npm test
```
