# CELD Group 4 — Vercel frontend deployment with approved SQLite

**Status (2026-11-30):** Deployment preparation only. `client/vercel.json` is committed on the review branch, but **no Vercel project, backend host, live URL, or deployed smoke test is claimed**. SQLite is confirmed by Group 4 as its selected database; instructor SRS/deployment approvals remain separate. Do not merge this branch until CI passes on its final SHA.

## Why a split deployment is required

CELD uses a static React/Vite frontend, a long-running ASP.NET Core API and **file-backed SQLite**. Vercel is appropriate for the **React frontend**. Vercel Functions' local filesystem is not suitable for a persistent SQLite database, and the existing .NET API is not a standard Vercel Functions runtime. Do not place `celd.db` in Vercel's static assets or `/tmp`.

Architecture (no rewrite of Profile D or ADR-002):

```text
Browser (https://YOUR-APP.vercel.app)
     | same-origin /api calls with cookies and X-CSRF-TOKEN
     v
Vercel React/Vite static site + external-origin /api rewrite
     | HTTPS proxy
     v
ASP.NET Core API on approved Docker-compatible host (one instance)
     |
     v
SQLite file on host's persistent mounted volume (/app/data/celd.db)
```

## A. Backend host first — Docker and persistent SQLite

The root `Dockerfile` compiles React and ASP.NET Core 9 together, and exposes the API on internal port **8080**. For a split deployment it is acceptable that this backend image also contains SPA static files; Vercel remains the browser-facing entry point. The backend must be hosted separately with a **durable volume** and an HTTPS public URL. Railway offers volumes; Render requires a paid web service for persistent disks. Do not deploy SQLite on an ephemeral free instance.

1. Create a new backend web/Docker service connected to the repo, selecting the reviewed release commit; use the **repository-root Dockerfile** and Docker build context.
2. Mount a managed persistent volume **at `/app/data`**. The Dockerfile's `VOLUME` declaration **does not** automatically provision durable cloud storage.
3. Configure nonsecret runtime values as appropriate to the host:
   - `ASPNETCORE_ENVIRONMENT=Production`
   - `ConnectionStrings__Celd=Data Source=/app/data/celd.db;Cache=Shared;Default Timeout=15` (may be environment configuration or host secret setting)
   - Container listens on `8080`; expose publicly via HTTPS host URL.
4. Configure **`Seed__Student1Password`**, **`Seed__Student2Password`**, **`Seed__StaffPassword`** **privately** in the hosting dashboard before first boot. Each must meet the 12-character requirement; never put actual values in GitHub or screenshots. Missing values on a clean DB cause explicit startup failure by design.
5. Assess **ASP.NET Data Protection key persistence** across process restarts: the cookie and CSRF secrets must remain readable. Use secure persistent key storage on the backend host; a persistent SQLite file alone does not automatically preserve encryption key material. Confirm with an actual restart and sign-in test.
6. Use **single instance** with a single SQLite volume. Verify file permissions, WAL behavior, backup/restore and that reservations/history survive a process restart.
7. Confirm `https://YOUR-BACKEND-HOST/api/health` returns HTTP 200 with `{"status":"healthy"}`. A healthy endpoint does **not** prove auth, data persistence or secure cookies.

## B. Deploy the frontend with Vercel

1. Open [Vercel → New Project](https://vercel.com/new) and connect the GitHub repository `Sjvr21/CELD-Group4`.
2. Set **Root Directory = `client`** (critical for this monorepo). Vercel uses `client/vercel.json`, `client/package.json`, `client/package-lock.json` and the Vite build.
3. Framework **Vite**; Install **`npm ci`**; Build **`npm run build`**; Output **`dist`**. These settings are recorded in `client/vercel.json`.
4. Start with the GitHub review branch as a Preview if practical, and review its build logs. Production can follow after the PR is approved/merged and the corresponding SHA has passed CI.
5. Until the backend rewrite is configured, the static UI might load but **login/reservation will not work** because `/api` is not connected. This is not a complete deployment.

## C. Route same-origin `/api` requests to the real ASP.NET backend

The existing `client/src/api.ts` calls `/api` relative to the **Vercel site origin** and uses `credentials: 'same-origin'`. The backend issues signed, HttpOnly, Secure-in-Production cookie sessions and expects CSRF tokens.

**Recommended path: Vercel project-level external-origin Routing Rule**, created in the dashboard after the backend is live:

| Vercel field | Value |
|---|---|
| Source | `/api/:path*` |
| Destination | `https://YOUR-BACKEND-HOST/api/:path*` |
| Action | **Rewrite** (not redirect) |
| Scope | Preview/Production as required; use a private demo database for Preview |
| Caching | **Do not cache** any `/api` response |

Publish the routing rule, and confirm `https://YOUR-VERCEL-DOMAIN/api/health` returns JSON **from the backend**. The repo's `Program.cs` now adds `Cache-Control: no-store` to **every** `/api` response to prevent CDN caching of user-specific and CSRF/session data. Do not add a blanket SPA rewrite that intercepts `/api`.

This preserves same-origin browser requests without altering React's credential mode or weakening CSRF. A direct API cross-origin fetch would need carefully designed CORS and cookie attributes; **do not change to `credentials: 'include'` or `SameSite=None` without a security review**.

**Checks after adding rule:** browser receives `CELD.Session` and `CELD.Antiforgery` cookies on Vercel domain, login works, `/api/auth/me` returns current session, CSRF-protected POST works, logout invalidates session, and headers are not cached. Review trusted-proxy/TLS settings. Do not print secrets or session cookie values.

## D. Deployed smoke, persistence and release sign-off (AC-15)

Once both hosts are live, use an isolated demo dataset and execute:

1. `GET /api/health` through Vercel → HTTP 200 JSON; verify correct proxy backend.
2. Visitor catalog and search; Student 1 login and reserve available Item → 201; Student 2 attempt same Item → 409.
3. Student 2 attempts Student 1 reservation detail/cancel → 404 without leaking data; Student attempts Staff pickup/return → 403.
4. Staff login, pickup `Reserved→CheckedOut` and return `CheckedOut→Returned`; verify History Events for creator and Staff, status and UTC times, then Student 2 can reserve the released item.
5. Restart backend instance, **without deleting volume**; verify history and previous reservations still exist, login/CSRF still work and backend data-protection keys survived.
6. Record the real HTTPS Vercel URL, backend host (no secrets), UTC time, deployed Git SHA, operator/test witness, HTTP results, sanitized screenshots/logs, and DB storage persistence settings.
7. Re-run provider-faithful **AC-04** and **AC-10** on real SQLite in CI and verify `AC-16` latency on the instructor-approved local environment; Vercel/HTTP smoke is not a substitute for those two tests.
8. Review backup and rollback. A former SQLite backup remains reachable in older Git history despite having been removed from the current branch tree; assess exposure and any credential rotation.

**Do not claim AC-15 or production readiness until these checks actually execute.**

## E. Deployment restrictions and risks

| Concern | Mandatory versus recommendation | Mitigation |
|---|---|---|
| SQLite must persist across restarts | **Mandatory** DR-005 / NFR-REL-002 / AC-15 | Volume mounted at `/app/data`, actual restart/smoke and safe backup/restore |
| Backend must be accessible securely | **Mandatory** NFR-SEC-001/002 and deployment | HTTPS, Secure cookies, CSRF, no caching, protected secrets and session key persistence |
| Provider-faithful race/atomic History | **Mandatory** AC-04 / AC-10 | Keep real SQLite UNIQUE/transactions and the original integration tests |
| Vercel SPA + API rewrite | Implementation choice | React on Vercel; route `/api` via an external origin rewrite |
| Separate hosting cost | Trade-off | Vercel frontend may use free allowances; SQLite backend needs durable storage, which might cost money |
| `EnsureCreated` upgrade strategy | Operational risk; formal migration recommended before schema evolution | Back up data and plan EF migrations prior to schema changes |

**Current missing information:** backend host provider and public HTTPS hostname, Vercel project/team, instructor-authorized deployment destination and production-secret distribution plan. Never supply passwords or private tokens in chat.

**References:** [Vercel Vite guide](https://vercel.com/docs/frameworks/frontend/vite); [Vercel external rewrites](https://vercel.com/docs/routing/rewrites); [Vercel Functions filesystem](https://vercel.com/docs/functions/runtimes); [Railway volumes](https://docs.railway.com/volumes); [Render persistent disks](https://render.com/docs/disks).
