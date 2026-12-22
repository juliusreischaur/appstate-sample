# appstate-sample

A one-page task list with Postgres, for trying [appstate](../appstate).

## Run

```powershell
docker compose up -d
```

Open `appstate-sample.sln` in Visual Studio and press F5. The app opens at http://localhost:5055.

Or from a terminal:

```powershell
dotnet run --project src/TasksApp --urls "http://0.0.0.0:5055;http://[::]:5055"
```

Open http://127.0.0.1:5055

Database: `localhost:5432`, user `app`, password `app`, database `appstate`.

To wipe it and load the seed data again: `docker compose down -v`, then `docker compose up -d`.

## Save and load

```powershell
dotnet pack ..\appstate\src\AppState.Cli -o ..\appstate\nupkg
dotnet tool restore
dotnet appstate save
dotnet appstate load
```

The connection string is in `appstate.json`. `DATABASE_URL` overrides it.

## Tests

The tests share one setup. It loads `fixtures/baseline` with `await State.Load(...)`, then starts the app.

```powershell
docker compose up -d
dotnet pack ..\appstate-dotnet\src\AppState -o ..\appstate-dotnet\nupkg
dotnet test tests/TasksApp.E2E
```

The first time, install the browser:

```powershell
powershell -File tests\TasksApp.E2E\bin\Debug\net9.0\playwright.ps1 install chromium
```
