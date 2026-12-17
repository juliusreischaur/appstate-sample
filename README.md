# appstate-sample

Sample one-page **Tasks** app (ASP.NET Core + Postgres) for trying [appstate](../appstate) save/load.

## Run the app

```powershell
docker compose up -d
dotnet run --project src/TasksApp --urls http://127.0.0.1:5055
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

`fixtures/baseline` is a committed **pg_dump custom-format** snapshot (~3 KB binary). Playwright’s `globalSetup` runs:

```powershell
dotnet appstate load fixtures/baseline
```

Then exercises the restored Tasks UI.

```powershell
docker compose up -d
dotnet tool restore
npm install
npx playwright install chromium
npm test
```
