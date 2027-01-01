# CoreX BankServer

A local test-only bank server that uses all CoreX class libraries:

- **DbNexus** and **DbNexus.PostgreSql** for PostgreSQL connections and transactions.
- **Aegis** for authentication, identity, authorization policies, and permission checks.
- **Vectra** for transport-independent command execution.
- **Networking.Contracts**, **Networking.Server**, and **Networking.Client** for network integration types and HTTP/gRPC server registration.

The server creates its demo tables on startup.

`Program.cs` configures and starts the server. REST routes are grouped by
resource in `Endpoints`, with shared request authorization in
`BankEndpointAuthorization`.

## Configure

Enter the connection string in PowerShell; the prompt masks typed input:

```powershell
$secret = Read-Host -Prompt 'PostgreSQL connection string' -AsSecureString
$env:DBNEXUS_POSTGRES_CONNECTION_STRING = [System.Net.NetworkCredential]::new('', $secret).Password
$env:BANK_SERVER_ADMIN_PASSWORD = 'change-me'
dotnet run --project examples\BankServer\BankServer.csproj --framework net8.0
```

The server listens at `http://127.0.0.1:5090` by default.

## Logins and roles

On first startup, the server creates the configured `admin` login as a
manager. The password defaults to `change-me` for this test application.
`BANK_SERVER_ADMIN_PASSWORD` is used only when that login is first created;
changing it later does **not** reset an existing password. Usernames are
case-insensitive and passwords are stored as hashes.

Managers create additional `Manager`, `Employee`, and `Customer` logins using
the clients or `POST /api/v1/users`. Create the customer record first and
provide its ID when creating a customer login. Employee customer creates,
updates, and deletes return `202 Accepted` and remain pending until a manager
approves them. Customers see only their own profile, accounts, passbooks,
beneficiaries, and outgoing transfers.

Customers may transfer between active accounts. The first transfer **over
INR 5,000** for a source/destination pair requires manager approval; exactly
INR 5,000 does not. A pending transfer blocks further transfers for that
pair and does not reserve funds; approval rechecks the balance. After one
transfer completes for the pair, subsequent transfers do not require that
first-transfer approval. Use the same `requestId` and identical fields when
retrying a transfer; check its status before issuing a new request ID.

## Dynamically loaded commands

The server loads trusted assemblies at startup from `BANK_SERVER_PLUGINS`;
separate multiple absolute paths using the OS path separator (`;` on Windows).
Build and load the sample before starting the server:

```powershell
dotnet build examples\BankServer.SamplePlugin\BankServer.SamplePlugin.csproj --framework net8.0
$env:BANK_SERVER_PLUGINS = (Resolve-Path examples\BankServer.SamplePlugin\bin\Debug\net8.0\CoreX.BankServer.SamplePlugin.dll).Path
dotnet run --project examples\BankServer\BankServer.csproj --framework net8.0
```

Each declarative operation implements `IBankDeclarativeCommand` (which extends
Vectra's `IDeclarativeRunner`) in its own class. Add `[CommandOwners("bank-info")]`,
`[CommandDescriptor("show", ...)]`, and any `[OptionDescriptor(...)]`
attributes as shown by `BankInfoPlugin` and `DescribeBankInfoCommand` in the
sample plugin's `Commands` folder. The owner maps to `/api/v1/commands/{owner}` and the descriptor
name maps to the `subcommand` query parameter. This endpoint supports one
owner and one operation segment. Names are case-insensitive.

The server discovers descriptors with `CommandDescriptorProvider`, validates
each operation's options with Vectra's `OptionValidator` at startup, and
checks the operation's `RequiredPermission` before execution. Query parameters
other than `subcommand` are options: required, empty, repeated and typed values
are validated before dispatch. Declared scalar types supported by Vectra's
`TypeConverter` are accepted; repeated values (`AllowMultiple`) are passed in
`context.Parameters` as an `object?[]`, while single values use their converted
CLR type. Access the authenticated caller with
`BankCommandContext.GetPrincipal(context)`. `subcommand` and `bank.principal`
are reserved and cannot be declared as options.

Invoke `POST /api/v1/commands/bank-info?subcommand=show` or
`POST /api/v1/commands/bank-info?subcommand=describe&topic=accounts&limit=2&tag=one&tag=two`
with an authenticated manager or employee token and body `{}`. Missing,
invalid or unknown options return HTTP 400; an unknown operation returns 404.
Legacy `IBankCommandPlugin` plugins remain supported. Plugins execute fully
trusted in the server process, may access injected services and are **not a
sandbox**; load only assemblies you trust. Invalid or duplicate plugin
definitions prevent startup. Built-in Vectra commands require a manager.

## Client applications

With BankServer running, open a separate PowerShell session in the repository
root. The console and web clients use the CoreX Networking HTTP client to
communicate with the server; neither connects directly to PostgreSQL.

Interactive console client:

```powershell
dotnet run --project examples\BankClient.Console\BankClient.Console.csproj --framework net8.0
```

Browser client:

```powershell
dotnet run --project examples\BankClient.Web\BankClient.Web.csproj --framework net8.0
```

Open `http://127.0.0.1:5091` and sign in with the BankServer credentials.
Both clients show role-specific workflows for customers, accounts, logins,
approvals, beneficiaries, and transfers. Set `BANK_SERVER_URL` before starting either
client if BankServer is not at `http://127.0.0.1:5090`. Set
`BANK_CLIENT_WEB_URL` to change the browser client's listening address.

The web client stores the server token in an in-memory session that expires
after 20 minutes of inactivity. Signing out clears the local session; the
demo server does not revoke tokens. Both applications are for local testing,
not production; their default HTTP connections are unencrypted.

## Authenticate

```powershell
$login = Invoke-RestMethod -Method Post -Uri http://127.0.0.1:5090/api/v1/auth/login `
  -ContentType 'application/json' -Body '{"username":"admin","password":"change-me"}'
$headers = @{ 'X-Bank-Token' = $login.token }
```

For the APIs below, replace IDs and account numbers with test data. Create
logins from the client or with `POST /api/v1/users`; switch `$login` by
authenticating as the required user. The existing Podman curl setup below can
call every role/approval endpoint using this helper:

```powershell
# Run after the Podman login below. $login must be the required role.
function Bank-Curl([string]$method, [string]$path, $body = $null) {
    $args = @('run', '--rm', '-i', 'docker.io/curlimages/curl:8.12.1',
              '--fail-with-body', '--silent', '--show-error', '-X', $method,
              '-H', "X-Bank-Token: $($login.token)")
    if ($null -ne $body) {
        $json = $body | ConvertTo-Json -Compress
        $json | podman @args -H 'Content-Type: application/json' --data-binary '@-' "http://host.containers.internal:5090$path"
    } else {
        podman @args "http://host.containers.internal:5090$path"
    }
}

# Manager: list/get/create logins.
Bank-Curl GET '/api/v1/users'
Bank-Curl GET "/api/v1/users/$userId"
$secret = Read-Host 'New login password' -AsSecureString
$password = [System.Net.NetworkCredential]::new('', $secret).Password
Bank-Curl POST '/api/v1/users' @{ username = 'customer1'; password = $password; role = 'Customer'; customerId = $customerId }
# Use role Employee or Manager and customerId = $null for staff logins.

# Employee: customer create/update/delete requests use the customer routes
# below and return an approval ID. Employee sees only their own requests.
Bank-Curl GET '/api/v1/customer-approvals'
Bank-Curl GET "/api/v1/customer-approvals/$approvalId"
# Manager:
Bank-Curl POST "/api/v1/customer-approvals/$approvalId/approve"
Bank-Curl POST "/api/v1/customer-approvals/$approvalId/reject"

# Customer: beneficiary management.
Bank-Curl GET '/api/v1/beneficiaries'
Bank-Curl GET "/api/v1/beneficiaries/$beneficiaryId"
Bank-Curl POST '/api/v1/beneficiaries' @{ accountNumber = $destinationAccount; nickname = 'Recipient' }
Bank-Curl PUT "/api/v1/beneficiaries/$beneficiaryId" @{ nickname = 'Updated recipient' }
Bank-Curl DELETE "/api/v1/beneficiaries/$beneficiaryId"

# Customer: use a fresh request ID only for a new transfer.
$requestId = [guid]::NewGuid().ToString()
Bank-Curl POST '/api/v1/transfers' @{ requestId = $requestId; sourceAccount = $sourceAccount; destinationAccount = $destinationAccount; amount = 5000.01; description = 'Test transfer' }
Bank-Curl GET '/api/v1/transfers'
Bank-Curl GET "/api/v1/transfers/$requestId"
# Manager: choose approve OR reject, not both.
Bank-Curl POST "/api/v1/transfers/$requestId/approve"
Bank-Curl POST "/api/v1/transfers/$requestId/reject"

# Manager or employee when the sample plugin is enabled.
Bank-Curl POST '/api/v1/commands/bank-info?subcommand=show' @{}
Bank-Curl POST '/api/v1/commands/bank-info?subcommand=describe&topic=accounts&limit=2&tag=one&tag=two' @{}
```

## Send requests with Podman

These PowerShell commands run a temporary curl container against BankServer
running on the host. Start the Podman machine if needed. Before starting
BankServer, set the following in the server's PowerShell session so the
container can reach it:

```powershell
$env:BankServer__Url = 'http://0.0.0.0:5090'
```

Then start BankServer as described above. Binding to `0.0.0.0` exposes the
test server beyond localhost; use only on a trusted network and restrict
access with the host firewall. Authentication and requests use unencrypted HTTP.
Stop the server and remove the variable to return to localhost-only access.

In another PowerShell session, check the server and log in using the configured
admin password:

```powershell
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  http://host.containers.internal:5090/health

$secret = Read-Host -Prompt 'BankServer admin password' -AsSecureString
$password = [System.Net.NetworkCredential]::new('', $secret).Password
$body = @{ username = 'admin'; password = $password } | ConvertTo-Json -Compress
$login = $body | podman run --rm -i docker.io/curlimages/curl:8.12.1 `
  --fail-with-body --silent --show-error `
  -H 'Content-Type: application/json' --data-binary '@-' `
  http://host.containers.internal:5090/api/v1/auth/login | ConvertFrom-Json
```

The examples below use `$login.token` from the login above. Run them in order
in the same PowerShell session to reuse the created customer and account IDs.
They change the configured database; use test data only.

`host.containers.internal` is resolved by Podman; host firewall rules must permit
the container's connection. Tokens and passwords are sent over unencrypted HTTP,
and the token is visible in the curl container's arguments.

### Customers

List customers (`GET /api/v1/customers`):

```powershell
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" `
  http://host.containers.internal:5090/api/v1/customers
```

Create a customer (`POST /api/v1/customers`). The generated email is unique:

```powershell
$email = "test-$([guid]::NewGuid().ToString('N'))@example.com"
$body = @{ fullName = 'Test Customer'; email = $email } | ConvertTo-Json -Compress
$customer = $body | podman run --rm -i docker.io/curlimages/curl:8.12.1 `
  --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" -H 'Content-Type: application/json' `
  --data-binary '@-' http://host.containers.internal:5090/api/v1/customers | ConvertFrom-Json
$customerId = $customer.id
$customer
```

Get a customer (`GET /api/v1/customers/{id}`):

```powershell
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" `
  "http://host.containers.internal:5090/api/v1/customers/$customerId"
```

Update a customer (`PUT /api/v1/customers/{id}`):

```powershell
$body = @{ fullName = 'Updated Test Customer'; email = $email } | ConvertTo-Json -Compress
$body | podman run --rm -i docker.io/curlimages/curl:8.12.1 `
  --fail-with-body --silent --show-error -X PUT `
  -H "X-Bank-Token: $($login.token)" -H 'Content-Type: application/json' `
  --data-binary '@-' "http://host.containers.internal:5090/api/v1/customers/$customerId"
```

Delete a customer (`DELETE /api/v1/customers/{id}`). This must happen before
opening an account for that customer. To continue with the account examples,
use a different customer ID here:

```powershell
$deleteCustomerId = Read-Host 'ID of a customer with no accounts to delete'
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -X DELETE -H "X-Bank-Token: $($login.token)" `
  "http://host.containers.internal:5090/api/v1/customers/$deleteCustomerId"
```

### Accounts and ledger

Open an account (`POST /api/v1/accounts`):

```powershell
$body = @{ customerId = $customerId } | ConvertTo-Json -Compress
$account = $body | podman run --rm -i docker.io/curlimages/curl:8.12.1 `
  --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" -H 'Content-Type: application/json' `
  --data-binary '@-' http://host.containers.internal:5090/api/v1/accounts | ConvertFrom-Json
$accountNumber = $account.accountNumber
$account
```

List accounts (`GET /api/v1/accounts`). Omit the query string to list all:

```powershell
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" `
  "http://host.containers.internal:5090/api/v1/accounts?customerId=$customerId"
```

Credit (`POST /api/v1/accounts/{accountNumber}/credit`):

```powershell
$body = @{ amount = 1250.50; description = 'Test deposit' } | ConvertTo-Json -Compress
$body | podman run --rm -i docker.io/curlimages/curl:8.12.1 `
  --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" -H 'Content-Type: application/json' `
  --data-binary '@-' "http://host.containers.internal:5090/api/v1/accounts/$accountNumber/credit"
```

Debit (`POST /api/v1/accounts/{accountNumber}/debit`):

```powershell
$body = @{ amount = 250.25; description = 'Test withdrawal' } | ConvertTo-Json -Compress
$body | podman run --rm -i docker.io/curlimages/curl:8.12.1 `
  --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" -H 'Content-Type: application/json' `
  --data-binary '@-' "http://host.containers.internal:5090/api/v1/accounts/$accountNumber/debit"
```

View the passbook (`GET /api/v1/accounts/{accountNumber}/passbook`):

```powershell
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" `
  "http://host.containers.internal:5090/api/v1/accounts/$accountNumber/passbook"
```

Close the account (`POST /api/v1/accounts/{accountNumber}/close`). Once closed,
it cannot receive further credits or debits:

```powershell
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -X POST -H "X-Bank-Token: $($login.token)" `
  "http://host.containers.internal:5090/api/v1/accounts/$accountNumber/close"
```

### Vectra commands

Execute a command (`POST /api/v1/commands/{command}?subcommand=...`), for
example listing customers:

```powershell
'{}' | podman run --rm -i docker.io/curlimages/curl:8.12.1 `
  --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" -H 'Content-Type: application/json' `
  --data-binary '@-' 'http://host.containers.internal:5090/api/v1/commands/customers?subcommand=list'
```

### Networking HTTP

The Networking endpoint accepts GET or POST. Its supported paths are
`/network/bank/health`, `/network/bank/customers`, and
`/network/bank/accounts`:

```powershell
podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  http://host.containers.internal:5090/network/bank/health

podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" `
  http://host.containers.internal:5090/network/bank/customers

podman run --rm docker.io/curlimages/curl:8.12.1 --fail-with-body --silent --show-error `
  -H "X-Bank-Token: $($login.token)" `
  http://host.containers.internal:5090/network/bank/accounts
```

This is a test application, not a production banking system. It has no persistent sessions, public TLS, regulatory controls, KYC, or real-money integration.
