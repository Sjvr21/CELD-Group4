# CELD Group 4 — Engineering review and release readiness (2026-11-30)

**Branch under review:** [PR #1](https://github.com/Sjvr21/CELD-Group4/pull/1), `review/group4-hardening-20261130`; changes are **not merged** to `main`.  
**Architecture:** Group 4 / Profile D feature-oriented handlers. [ADR-001](ADR-001.md) remains original organization rationale; [ADR-002](ADR-002.md) records the existing provider-enforced concurrency and transaction choice.  
**Requirements baseline:** repository SRS v1.1.1 is marked *Proposed baseline — instructor approval required*. **Group 4 has confirmed SQLite as its approved relational database provider (2026-11-30)**. The instructor's formal SRS approval and remaining environment sheet/deployment authorization are not supplied/verified.  
**Release conclusion:** **NOT YET PRODUCTION-READY / AC-15 NOT DEMONSTRATED**. This is a candidate hardening branch, not an approved deployment.

## Latest verified regression — seed provisioning hardening

**Subsequent branch evidence:** [CI verde 33/33 — run 46471276449](https://github.com/Sjvr21/CELD-Group4/actions/runs/46471276449), SHA `2adfe91e3ec5e553aff9db4012c3617a3dce1f48`, observed **33 passing / 0 failing / 0 skipped** tests with server/frontend build and publish successful. The new `DR02_Fresh_database_refuses_missing_required_student_passwords` test demonstrates the startup now **fails clearly** if mandatory new Student/Staff seed credentials are missing, instead of silently creating an incomplete set of accounts. Existing seeded accounts are not reset on restart. This addresses the earlier Day 3 provisioning finding and relates to SRS §2.3 and DR-002. **The later single-line `Pooling=False` test cleanup change must be validated by its own final green run**. All production/deployment gates below remain open.

## Frontend host choice: Vercel (2026-11-30)

Group 4 requested **Vercel for the React/Vite frontend**. [VERCEL_DEPLOYMENT.md](VERCEL_DEPLOYMENT.md) records the configuration (Vercel project root `client`, `client/vercel.json`, reverse-proxy `/api` routing) and the separate need to host the ASP.NET Core API with persistent SQLite. The API now marks all `/api` responses `Cache-Control: no-store` to prevent caching of session-specific data; a regression test covers that header. **No live deployment is verified and AC-15 remains pending**. This frontend preference does not independently establish instructor approval of the hosting environment.

## Provider selection update — 2026-11-30

**Team-approved database: SQLite (file-backed, EF Core).** This explicit confirmation from Group 4 resolves the team's earlier *provisional SQLite selection*. Provider-faithful AC-04 concurrent reservation and AC-10 forced History failure tests already exercise SQLite itself, so a provider migration or redesign would add unnecessary risk. Provider approval is not a proxy for instructor sign-off, production host approval, or witnessed AC-15 smoke evidence. Retain persistent storage, safe SQLite backups, concurrency limits and schema-evolution planning as operational requirements.

## 1. What was examined

- [SRS v1.1.1](SRS-v1.1.1.md): BR-AUT-001–003; BR-RES-001–008; FR-AUT/CAT/RES/ERR; DR-001–006; NFR-SEC/REL/TEST/TRC/DOC/CI/DEP/PERF; AC-01–16.
- Actual `server/Celd.Api` and `client` code, [ADR-001](ADR-001.md), [architecture overview](ARCHITECTURE.md), [test plan](TEST_PLAN.md), [RTM](RTM.md), and [implementation ledger](IMPLEMENTATION_STATUS.md).
- Prior Day 3 review findings: missing Day 2 reviewer minutes/revised ADR, tracked SQLite backup, outdated evidence statements, SRS/approved environment ambiguity, `EnsureCreated` migration limitation, optional seed-password dependency, concentrated UI, `npm install` with lockfile.
- GitHub Actions logs (not just workflow source). [Prior green main run](https://github.com/Sjvr21/CELD-Group4/actions/runs/43779291097) had 30 passed. [Review branch green run](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470612477) recorded **32 passed / 0 failed / 0 skipped**, build and publish success with real file-backed SQLite, on SHA `77836ae6f713f170bf933697052c30af0b82bc13`. **Later commits require a new passing CI run**.

## 2. Changes and design rationale

| Change | Requirement / classification | Benefit | Risk / trade-off |
|---|---|---|---|
| Added AC07 negative tests for Student/Visitor `return` and Staff queue | **Mandatory behavior** BR-AUT-003, AC-07; verification hardening | Prevents partial authorization evidence; asserts persisted status/history unchanged | More CI time; test fixtures must remain role-correct |
| Added DR04 history actor, event status, chronological-order test | **Mandatory behavior** BR-RES-004, DR-004, FR-RES-007; verification hardening | Verifies actors and history order, not only event count | Does not establish UTC serialization semantics across a deployed environment |
| Preserved AC04 simultaneous two-Student HTTP check and SQLite UNIQUE index | **Mandatory** BR-RES-002/NFR-REL-001/AC-04 | Database invariant survives application precheck races | SQLite-specific filtered-index syntax must change on a different provider |
| Preserved AC09 stale transitions + AC10 forced History failure | **Mandatory** BR-RES-003–004/006, NFR-REL-002, AC-09/10 | Only one allowed transition; history and status commit together | Real provider required; a mock/in-memory substitute is insufficient |
| `npm ci` in workflow and Docker; extra TypeScript static check | **Mandatory** reproducible build behavior under NFR-CI-001; implementation choice | Uses committed lockfile and fails on inconsistent dependencies | CI may fail until lockfile is updated correctly; network registry still required |
| Clean-checkout guard for lockfile and tracked SQLite files | **Mandatory to verify** AC-13/NFR-DOC-001, plus **optional hardening** | Catches missing lockfile and accidental committed databases during PR builds | Fresh CI checkout is **not** a full independent README walkthrough |
| Remove tracked `celd.db.backup-20261108-103502` from branch tree, extend ignore patterns | Security hardening, supports NFR-SEC-002; requires incident follow-up | Prevents future checkout and straightforward accidental re-add | Previous public Git commits still contain the blob; deletion is **not** history erasure |
| Fail fast on missing new seed-account passwords, with DR02 test | **Mandatory sample-data setup** (SRS §2.3, DR-002) | Prevents a usable-looking but incompletely provisioned API | Fresh deployment must supply private initial seed values; existing accounts remain unchanged |
| Add ADR-002; update README, TEST_PLAN, RTM and ledger | **Mandatory** documentation/traceability NFR-TRC-001/NFR-DOC-001 | Explains architecture decisions, trade-offs and executed evidence | Actual Day 2 reviewer comments/instructor approval are still missing |

**No feature rewrite:** the existing Profile D ownership, central lifecycle policy, transaction boundary and SQLite model are retained. There was no evidence justifying a move to a central ReservationService. Removing the backup from the working tree is safe for source code but does not retroactively secure the Git history.

## 3. Actual execution evidence

| Check | Execution / observed status | Acceptance scope |
|---|---|---|
| Automated build, TypeScript, real SQLite unit/integration tests | [Green #46470612477](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470612477): **32 passed**, 0 failed, 0 skipped; backend/frontend builds and publish succeeded | Automated coverage only |
| Provider-faithful competition | `AC04_Concurrent_http_requests_real_sqlite_at_most_one_active`; `AC04_Physical_unique_index_prevents_bypassing_handler` executed in passing suite | BR-RES-002, AC-04 |
| Ownership and Staff restrictions | `AC05_Ownership_isolated_student_cannot_read_or_cancel_other` and added `AC07_Student_and_visitor_cannot_return_or_open_staff_queue` executed in passing suite | BR-AUT-002/003, AC-05/07 |
| Invalid/stale transition | Both `AC09_` tests and lifecycle unit cases in passing suite | BR-RES-003/006, AC-09 |
| Atomic history on storage failure | Both `AC10_` cases force SQLite trigger failure on History INSERT and verify no partial state | BR-RES-004, NFR-REL-002, AC-10 |
| CI failure detection | [Red #46470316207](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470316207), **intentionally failing xUnit assertion**; [green after removal #46470582436](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470582436) | AC-14, subject to retained run/log |
| Performance bound 50 Items / 100 historical Reservations | Test passed as part of CI (see `PerformanceTest.cs`); **individual timings from instructor-approved local machine not supplied** | AC-16 **partial** |
| Clean checkout | GitHub PR workflow uses checkout of commit and builds/tests; new guard checks lockfile and absence of committed SQLite DBs once final CI is green | AC-13 **partial**; fresh-clone reviewer procedure not yet documented as executed |
| Browser, deployed smoke, persistent restart | Team has stated these work, but the repo has no dated/witnessed results/host URL for this review | **Not independently verified**; AC-11/12/15 remain open in the evidence matrix |

**Evidence rule:** a developer/tester statement is not the same as a dated test result. For manual checks, collect exact steps, tester/witness, environment, SHA, observed response, and sanitized screenshot/log. Do not publish credentials, cookies, session tokens or production data.

## 4. Explicit mandatory release gates

The following come from the SRS; they are **not optional improvements**.

1. **Baseline and environment:** **SQLite is approved by Group 4** and retained as the chosen real relational provider. Obtain the instructor-approved SRS and outstanding environment sheet for SDK/Node and authorized deployment target. Do not describe instructor sign-off as verified without the actual sheet. If the instructor explicitly mandates another database in future, review ADR-002 and rerun AC-04/AC-10 on the changed real provider.
2. **Authentication and negative paths:** validate in the deployed environment that cookies are Secure/HttpOnly, HTTPS termination, session revocation and CSRF enforcement work. Keep Student/Staff credentials in the approved secret manager; never in Git or logs. AC-02, AC-05, AC-07, NFR-SEC-001–002.
3. **Functional E2E:** with a clean test Item, demonstrate Visitor catalog → Student reservation → other Student blocked → Staff pickup → return → new Student reservation; verify owner isolation, invalid/repeated transitions and preserved history. Record witness, timestamp, SHA and observed results. AC-01–12.
4. **Fresh clone/documentation:** independent reviewer follows README from a new clone with approved tools, secure seed, build, test and browser run. Retain logs, failure notes and SHA. AC-13.
5. **CI:** preserve [red](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470316207) and [corrected green](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470582436) AC-14 evidence; require a **green CI check on final PR HEAD** and check artifacts/TRX before merge. NFR-CI-001.
6. **Performance:** on instructor-approved local hardware with ≥50 Items and ≥100 historical reservations, warm the app and record catalog and staff-list latency; bound is ≤2s. Document hardware, OS, versions, observations and test SHA. AC-16/NFR-PERF-001.
7. **Approved deployment:** secure target, persistent DB volume or approved relational database, encryption/HTTPS, secret configuration, migration and backup/recovery policy, exact deployed SHA, full post-deployment smoke plus restart persistence and rollback evidence. AC-15/NFR-DEP-001. No deployment result is currently claimed.

## 5. Deployment and rollback procedure (NOT EXECUTED)

**Prerequisites:** instructor-authorized host/address and access; approved database/provider; secure secret distribution, HTTPS, storage persistence, account seed plan and backup/restoration capability. Do not treat a `dotnet publish` artifact as a deployed service.

- From a reviewed clean checkout at the exact release SHA: `dotnet test tests/Celd.Api.Tests/Celd.Api.Tests.csproj -c Release --logger 'trx;LogFileName=celd-tests.trx' --results-directory TestResults`; in `client`: `npm ci && npm run check && npm run build`. Record results and SHA.
- In a controlled environment, configure `ASPNETCORE_ENVIRONMENT=Production`, `ConnectionStrings__Celd` pointing to approved **persistent** storage, TLS termination and trusted proxy rules, secure `Seed__...` values from secrets, and controlled permissions. Never insert secret values in screenshots, CLI logs or repository files.
- Deploy immutable package/container artifact matching the tested SHA. Verify `/api/health`, then run authenticated functional smoke against an **isolated approved demo dataset**, e.g. `scripts/smoke.py` with private seed credentials. This smoke **changes reservation data**, so do not run it casually on production accounts/items. Preserve sanitized HTTP statuses, history and catalog results.
- Restart process/instance while preserving the DB volume, verify returned/cancelled reservations and HistoryEvents remain. Capture exact deployed commit, time, witness, environment and site URL.
- Roll back by stopping writes, restoring the previous identified application artifact plus the **compatible** reviewed database backup if needed, and repeating health/auth/reservation smoke. Coordinate any schema change with backup before rollout; `EnsureCreated` does **not** perform upgrades.

## 6. Remaining risk / optional improvements

| Category | Classification | Reason / follow-up |
|---|---|---|
| Git history with previously tracked SQLite backup | **Security risk requiring review** | Current-tree removal is insufficient; inspect historical blob exposure through an authorized process. Coordinate Git-history rewrite if permitted, and rotate credentials if found compromised. |
| EF `EnsureCreated` / no incremental migration strategy | **Release engineering risk**; migrations are recommended for persistent schema evolution | Do not adopt untested migrations or destroy existing historical reservations; design provider-approved migration plan first. |
| Historical list includes all events | **Optional optimization** | Measure payload and 50/100 performance before refactoring projections. |
| React's large `App.tsx` | **Optional refactor** | Split view components by feature when maintenance warrants; do not change behavior merely to satisfy an architecture label. |
| Action SHA/container digest pinning | **Recommendation unless instructor policy mandates it** | Improves supply-chain immutability; coordinate runtime/toolchain approvals before changing pinned versions. |
| Idempotency keys, waitlists, notifications, new reservation features | **Out of current SRS scope** | Do not introduce new product requirements without approved change control. |

## 7. Evidence required from the team

Please supply or point to: (a) the **instructor-approved SRS copy** or explicit sign-off, (b) the **instructor environment sheet** confirming remaining SDK/Node and deployment target (**SQLite already approved by Group 4**), (c) **Day 2 review comments / revised ADR** if they exist, (d) dated **manual E2E, keyboard and restart evidence**, (e) approved target URL/deployment workflow and non-secret configuration description, and (f) local AC-16 timings. **Do not send passwords, tokens or database copies.**

Once those are available, final release acceptance can be evaluated against **actual evidence** rather than inferred from source code or the earlier green CI runs.
