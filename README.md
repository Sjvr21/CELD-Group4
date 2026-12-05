# CELD — Campus Equipment Lending Desk

COMP 3402 · Group 4 · Profile D

Students browse and reserve campus equipment. Staff record pickup and return.
The catalog is public; borrowing requires a provisioned account.

**Live site:** https://celd-group4.vercel.app

## Run locally 

Local testing uses SQLite. You do **not** need Vercel, PostgreSQL, Docker, or
helper scripts. Local data is separate from the live website.

### 1. Install the prerequisites and clone

- Git
- .NET SDK **9.0.3xx**, matching `global.json` (9.0.300 or a later patch in that feature band)
- Node.js **22** with npm (CI uses 22.16.0)

Check your installation:

```text
git --version
dotnet --version
node --version
npm --version
```

Clone the repository, or use `git pull` if you already have a checkout:

```text
git clone https://github.com/Sjvr21/CELD-Group4.git
cd CELD-Group4
```

### 2. Set the three local account passwords (first setup only)

From the repository root, open the API folder:

```text
cd server/Celd.Api
```

Run these commands, replacing each placeholder with the password provided
privately by the team. Each password must contain at least 12 characters.
For your own independent local test, you can choose your own strong passwords.

```text
dotnet user-secrets set "Seed:Student1Password" "<student-1-password>"
dotnet user-secrets set "Seed:Student2Password" "<student-2-password>"
dotnet user-secrets set "Seed:StaffPassword" "<staff-password>"
```

These values are stored outside the repository by .NET. Do not put actual
passwords in source files or commit them to GitHub. Keep the privately supplied
credentials available for signing in. The live site's passwords do not
configure your local accounts automatically.

| Account | Email | What it can do |
| --- | --- | --- |
| Student 1 | `student1@celd.local` | Reserve equipment, view own records, cancel before pickup |
| Student 2 | `student2@celd.local` | Test a second student's access and competing reservations |
| Staff | `staff@celd.local` | View all reservations, record pickup and return |

### 3. Start the API — terminal 1

Still in `server/Celd.Api`, run:

```text
dotnet run
```

The checked-in launch profile selects Development mode and port **5050**.
On first startup the API creates `celd.db`, 16 equipment items, and the
accounts for which you supplied passwords. Keep this terminal running.

Check http://127.0.0.1:5050/api/ready — it should show `{"status":"ready"}`.
`/api/health` checks the running process; `/api/ready` also queries the database.

### 4. Start the frontend — terminal 2

Open a **new terminal at the repository root**:

```text
cd client
npm ci
npm run dev
```

Open **http://127.0.0.1:5173**. Keep both terminals running.
On Windows PowerShell, use `npm.cmd` instead of `npm` if script execution is blocked.
For later sessions, just run `dotnet run` in the API folder and `npm run dev`
in the client folder; passwords and SQLite data persist.

## Test the application

From a third terminal at the **repository root**:

```text
dotnet test
```

`CELD.sln` includes the API and tests. The tests create isolated SQLite databases
and their own test credentials; they do not modify your local or hosted data.

To build both parts:

```text
dotnet build
cd client
npm run build
```

### Five-minute manual test

1. Browse equipment without signing in. Type a search, choose a category, or
   select **Available only**; results update immediately.
2. Leave all filters clear. With **5 per page**, use **Next** to see item 6.
   Change the page size to 20 to see all 16 seeded items together.
3. Sign in as Student 1 and click **Reserve** beside an available item.
4. Open **My reservations**. The new record should say **Awaiting pickup**.
   You can cancel it here, or leave it reserved for the next step.
5. Sign out, sign in as Staff, and use **Record pickup**, then **Record return**.
   Expand **History** to see each event and its actor.
6. Sign in as Student 2 to confirm that another student's records are not visible
   and that equipment with an active reservation cannot be reserved twice.

Reservations have automatic status filtering and their own pagination.
Actions are shown directly on each row; no details popup is required.
Pagination runs in the frontend over the existing API responses.

## Troubleshooting

| Problem | What to check |
| --- | --- |
| .NET SDK not found | Install the 9.0.3xx SDK selected by `global.json`; .NET 10 alone does not satisfy it. |
| Frontend cannot load equipment | Keep the API running on port 5050. Check `/api/health` first. |
| Invalid credentials | Use the password set when that account was first created. Changing seed settings does not reset existing passwords. |
| No local accounts | Set all three user secrets from `server/Celd.Api`, then restart the API. Missing accounts are created on startup. |
| CSRF / secure-cookie error on local HTTP | Use plain `dotnet run` with its launch profile, not `--no-launch-profile`. Do not disable CSRF. |
| Local run tries to reach PostgreSQL | Remove `DATABASE_URL` and `VERCEL` from your terminal environment before starting. Local testing should use SQLite. |
| Port already in use | Stop the older API or Vite process and restart. Use the URL Vite prints if port 5173 is occupied. |

Do not delete a database containing reservations/history to reset a password.
Ask the team for an account reset instead. `.env` files are **not** automatically
loaded by this .NET app; use user secrets for the local setup above.

## Architecture (unchanged)

The backend uses **feature modules and feature handlers**, as specified in
[ADR-001](docs/ADR-001.md). There is no central ReservationService.

```text
client/                     React + TypeScript + Vite frontend
server/Celd.Api/
  Features/Authentication/  Cookie sign-in/out and CSRF
  Features/Catalog/         Public equipment queries
  Features/Reservations/    Reserve, cancel, query, and history
  Features/Lending/         Staff pickup and return
  Domain/                   Entities and transition rules
  Data/                     EF Core context and initial seed
  Security/                 Session validation and user identity
tests/Celd.Api.Tests/       Unit and real relational integration tests
docs/                      Requirements, architecture, and test evidence
```

SQLite is the default for local setup and regression tests. CI also runs the same
suite against PostgreSQL 18.7, matching the hosted production version. Authorization, CSRF, legal status transitions, the one-active-
reservation constraint, and transactional history remain enforced by the API.

## GitHub CI and deployment

Pushes to `main` run GitHub Actions (build, tests, frontend build, artifacts)
and build the full app on Vercel. Two Vercel Deployment Checks require
`build-test (sqlite)` and `build-test (postgres)` before assigning the production
domain. Do not bypass failed checks. Never commit credentials or databases.

See [deployment details](docs/VERCEL.md), [test plan](docs/TEST_PLAN.md), and
[requirements traceability](docs/RTM.md) for detailed evidence and remaining
course acceptance checks. The team confirmed instructor approval for Vercel;
no separate environment sheet was supplied. Deployment does not imply final course acceptance.

For PostgreSQL test commands, exact results, known limitations and team defense
notes, see [review evidence](docs/REVIEW_EVIDENCE.md) and [ADR-002](docs/ADR-002.md).

## Reservation policy — approved local extension (CR-001)

Each student may hold up to **3 active reservations**, including checked-out equipment. Collect a pending reservation within **3 days (72 hours)** of creation. At/after that deadline it is cancelled automatically with an `Expired` history event when the catalog/reservations are next accessed or an operation is attempted. Refresh the screen to see current state. Already checked-out equipment never expires automatically.

Existing pending reservations older than 72 hours are affected on next access. No database deletion or schema migration is required; the deadline uses the existing creation timestamp. See [change request](docs/CR-001.md) and [architecture decision](docs/ADR-003.md). This local extension has not yet been deployed. Run `dotnet test` for regression and new policy tests.

Staff can search the Lending desk by student name, equipment name or asset code. Search updates while typing, combines with the status filter and resets pagination to the first page. It filters already-authorized records in the browser; it does not change API permissions or add server-side pagination.

Database initialization adds missing demo equipment by unique asset code without overwriting existing items or deleting reservations. The expanded catalog has 16 seeded items. Hosted databases require an explicit initialization step; a frontend deployment alone does not add inventory.
