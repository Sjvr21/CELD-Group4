# Vercel deployment

## Earlier deployment verification on 2026-11-30

For the current engineering review, see [REVIEW_EVIDENCE.md](REVIEW_EVIDENCE.md).
The observations below predate that review and are not evidence for its new SHA.

- React production build: passed.
- .NET Release build: passed (five existing test-project warnings).
- Existing SQLite test suite: 30 passed, 0 failed, 0 skipped; report at
  `TestResults/vercel-predeploy.trx`.
- Staged Vercel container: health and React HTML returned successfully.
- Live PostgreSQL smoke: three account logins, reservation, duplicate conflict,
  ownership isolation, staff authorization, pickup, return, stale/repeated action
  rejection, retained history, re-reservation, cancellation cleanup, and logout
  all passed. Smoke history is retained in the fresh demo database.
- This smoke is sequential; it is not PostgreSQL AC-04 concurrency or AC-10
  injected-failure certification. Those existing tests ran against SQLite.

The root `Dockerfile.vercel` builds React and serves it with the existing .NET API.
The Vercel project must use the **Container** framework and the repository root,
not `client/`. The region is `iad1`.

## Database and accounts

Production uses the Neon Marketplace `DATABASE_URL` (server-only). Connections
verify the database TLS certificate. Local development and the existing test
suite continue to use SQLite when `DATABASE_URL` is absent. Local SQLite data
is not uploaded or migrated automatically.

For a **new, empty database**, supply `DATABASE_URL` and the three private
`Seed__Student1Password`, `Seed__Student2Password`, and `Seed__StaffPassword`
environment variables, then run the built API with `--initialize-database`.
This creates the initial schema and demo accounts, then exits. Do not run it
as a schema-upgrade mechanism: future schema changes need reviewed migrations.
Production instances do not initialize or reseed the database at startup.

Data Protection keys are shared through PostgreSQL so login and CSRF cookies
work across container instances and redeployments. Only the managed Vercel
ingress is trusted for the forwarded HTTPS scheme in the Vercel container.

Deployment-specific demo passwords are stored locally in the gitignored,
permission-restricted `.env.celd-credentials.local`. Keep this file private.
The demo emails are `student1@celd.local`, `student2@celd.local`, and
`staff@celd.local`. Existing local accounts retain their own passwords.

## Release

Run the React build and .NET tests, then deploy from the repository root:

```sh
npx vercel project inspect --non-interactive
npx vercel deploy --prod --skip-domain
# Verify the staged deployment, then:
npx vercel promote <verified-deployment-url>
```

`.vercelignore` and `.dockerignore` exclude secrets, local databases, database
backups, dependency directories, and test output from deployment artifacts.

## Automatic deployment from GitHub

The Vercel project is connected to `Sjvr21/CELD-Group4`, production branch
`main`. Pushing to `main` starts CELD CI and a Vercel production deployment.
Pull requests run CI and create Vercel previews. CI uses `npm ci`, builds the
client and API, runs SQLite and PostgreSQL 18.7 integration suites, and uploads test evidence
and the published application.

Two project Deployment Checks now block production alias assignment until GitHub
`build-test (sqlite)` and `build-test (postgres)` succeed for the deployed commit.
Builds still run independently; production promotion is gated. Never force-promote
around failed checks. Both jobs must keep these names or the checks must be updated.
The Neon database is connected only to Production. Preview backend requests
require a separately provisioned preview database; production data is not
shared with previews.

## Recovery and rollback

1. Record the failing deployment URL/SHA and inspect sanitized build/runtime logs.
2. For an application-only regression, select the previously verified production
   deployment in Vercel and roll back, or use `npx vercel rollback <deployment-url>`
   from the linked project after checking team/project. Then smoke-test that release.
3. Rollback changes application traffic, not database data. These review changes
   introduce no schema migration. Do not delete/reseed production to recover.
4. For data loss or schema incompatibility, restore a reviewed Neon backup/branch
   into an isolated target, verify retained history/relationships and application
   compatibility, then explicitly switch the production connection and redeploy.
   No backup restore drill has been executed; recovery time/data-loss targets are
   not established. EnsureCreated is not a schema-upgrade strategy.
5. Vercel rollback can disable automatic domain assignment; restore the intended
   checked-release flow after recovery. Never bypass failed required checks.

`/api/health` is liveness; `/api/ready` checks the application database table.
No alerting service or automatic backup verification has been configured.

## Current review release

`0b27bc018443306e129d334ca866209f8c863285` passed both CI providers, both Vercel
Deployment Checks, deployed authentication/lending/negative-path smoke and record
persistence across deployment replacement. See [deployed evidence](evidence/deployed-smoke.json).
This is agent-executed verification; human witnessing and recovery drills remain
outstanding. Later documentation-only commits do not change the tested application.
