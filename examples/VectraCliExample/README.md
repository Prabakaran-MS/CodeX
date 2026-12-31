# VECTRA CLI Example

An interactive console app hosted by .NET `IHost`. It also starts a small ASP.NET Core web host and dynamically loads the math command library from the application output directory.

## Run

From the repository root:

```powershell
dotnet run --framework net8.0 --project examples/VectraCliExample/VectraCliExample.csproj
```

## Commands

- `text echo <text>` — print text
- `people greet [name]` — greet a person
- `system time [--format <format>]` — show the local time, optionally using a custom .NET date/time format
- `math add <a> <b>` — add
- `math subtract <a> <b>` — subtract
- `math multiply <a> <b>` — multiply
- `math divide <a> <b>` — divide
- `math modulo <a> <b>` — remainder
- `math power <base> <exponent>` — exponentiation
- `math min <a> <b>` / `math max <a> <b>` — minimum or maximum
- `math average <a> <b> [number ...]` — arithmetic mean
- `math sqrt <number>` / `math abs <number>` — square root or absolute value
- `help` — list commands
- `exit` / `quit` — leave the app

Each runner declares its owner path with constants from `CommandOwnerNames` and its descriptor with attributes. `CommandDescriptorProvider` discovers those declarations, while `CommandRunner<TContext, TResult>` adapts the app's typed context/result to VECTRA's `ICommandHandler` contract. `OptionValidator` checks option metadata at startup; the dispatcher parses declared options and enforces their behavior flags.

The math library keeps shared parsing/result utilities and owner names under `VectraCli.MathLib/Shared`, reusable runner bases under `VectraCli.MathLib/Runners`, and individual command handlers under `VectraCli.MathLib/Commands/Arithmetic` or `Advanced`. The host exposes `GET /health` and `GET /commands`. Set `VECTRA_CLI_WEB_URL` to change the default listener URL (`http://127.0.0.1:5080`).
