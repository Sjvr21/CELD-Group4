# Requirements Traceability Matrix — Group 4 / Profile D

## Actualización de verificación humana — 2026-12-04

Sergio Velez confirmó en la conversación que completó la verificación humana y que todo estaba correcto en los entornos **local y desplegado**, el 4 de diciembre de 2026 (America/Puerto_Rico).

Procedencia: declaración del integrante, no observación directa del agente. Esta confirmación reemplaza la afirmación general anterior de que no había verificación humana reportada. Confirmación posterior de Sergio: comprobó todos los puntos de la lista consultada: teclado y estados de pantalla, inicio de sesión → reserva → entrega → devolución, rechazo de operación sin permiso, persistencia e instalación siguiendo README. Resultado global informado: correcto. AC-11 y la parte humana de AC-12/13/15 cuentan ahora con confirmación del integrante. No se aportaron capturas, resultados detallados por paso ni SHA probado; no se presume un ensayo de recuperación ni una nueva medición de rendimiento. La vinculación con la revisión final exacta permanece pendiente.

Registro: `docs/evidence/day7-human-verification.json`.


Updated 2026-11-30. Baseline: team-attested approved SRS v1.1.1. No newer feedback,
revised ADR or separate environment sheet supplied. Vercel approval reported by team.

**Evidence:** [review report](REVIEW_EVIDENCE.md), local immutable-code results at
`ab09afd9da880e76a0728b4c8246df91b6cfdc31`, and
[CI run 46506341712](https://github.com/Sjvr21/CELD-Group4/actions/runs/46506341712)
at `5d3f36c667e154fb07fb92d35c3ab816f784d1a8`: 32/32 tests on SQLite and
32/32 on PostgreSQL 18.7, server/client builds and publication passed.
`5d3f36c` has identical application/test code to `ab09afd`; only the CI database
version differs. CI artifacts retain TRX and revision/environment metadata.

**PASS (API)** means the listed automated API/persistence scope passed, not that
all browser/course acceptance is complete. **PARTIAL** and **NOT VERIFIED** are
not passes. Human witness, visual/keyboard and operational gaps remain explicit.

| SRS ID | Design / responsibility | Implementation location | Verification | Observed result | Verified revision |
|---|---|---|---|---|---|
| `BR-AUT-001` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | AC02/AC05; Student_identity_cannot_be_spoofed_and_passwords_are_hashed | PASS (API): session identity overrides supplied studentId. | `5d3f36c` |
| `BR-AUT-002` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | AC02/AC05/AC07; API_Requires_csrf | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `BR-AUT-003` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | AC07/AC08 | PASS (API): Student/Visitor pickup and return refused. | `5d3f36c` |
| `BR-RES-001` | CreateReservation + DB filtered unique index | `server/Celd.Api/Features/Reservations/CreateReservation.cs; Data/CeldDbContext.cs` | AC03/AC04 real SQLite/PostgreSQL race/index | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `BR-RES-002` | CreateReservation + DB filtered unique index | `server/Celd.Api/Features/Reservations/CreateReservation.cs; Data/CeldDbContext.cs` | AC03/AC04 real SQLite/PostgreSQL race/index | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `BR-RES-003` | Shared transition policy + CAS | `server/Celd.Api/Domain/ReservationLifecycle.cs; Features/Reservations/ReservationTransitions.cs` | LifecycleUnitTests; AC06/AC07/AC08/AC09 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `BR-RES-004` | Atomic creation/transition/history transaction | `server/Celd.Api/Features/Reservations/CreateReservation.cs; ReservationTransitions.cs` | AC10 real SQLite/PostgreSQL trigger failure | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `BR-RES-005` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `BR-RES-006` | Shared transition policy + CAS | `server/Celd.Api/Domain/ReservationLifecycle.cs; Features/Reservations/ReservationTransitions.cs` | LifecycleUnitTests; AC06/AC07/AC08/AC09 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `BR-RES-007` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PARTIAL: persisted availability passes API tests; current browser refresh not verified. | `5d3f36c` |
| `BR-RES-008` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | Source review App.tsx and feature route mappings; AC06/AC08 | PASS (source/API): no delete UI or route; terminal records/history retained. | `5d3f36c` |
| `FR-AUT-001` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | AC02/AC05/AC07; API_Requires_csrf | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-AUT-002` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | AC02/AC05/AC07; API_Requires_csrf | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-AUT-003` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | Source review App.tsx; AC02/AC07/AC08 | PARTIAL: server roles verified; current role navigation display not browser-verified. | `5d3f36c` |
| `FR-CAT-001` | Public Catalog + authoritative availability | `server/Celd.Api/Features/Catalog/CatalogEndpoints.cs; Data/CeldDbContext.cs` | AC01 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-CAT-002` | Public Catalog + authoritative availability | `server/Celd.Api/Features/Catalog/CatalogEndpoints.cs; Data/CeldDbContext.cs` | AC01; browser empty state | PARTIAL: case-insensitive search/filter/empty API result passed; visual empty state unverified. | `5d3f36c` |
| `FR-CAT-003` | Public Catalog + authoritative availability | `server/Celd.Api/Features/Catalog/CatalogEndpoints.cs; Data/CeldDbContext.cs` | AC01 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-RES-001` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-RES-002` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-RES-003` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-RES-004` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-RES-005` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-RES-006` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `FR-RES-007` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC08 actor/time/order assertions; AC10 rollback | PASS (API): actors, UTC timestamps and chronological history verified. | `5d3f36c` |
| `FR-ERR-001` | ProblemDetails HTTP errors | `server/Celd.Api/Common/ApiErrors.cs; Program.cs` | API_Validation; AC09; source review ApiErrors | PARTIAL: controlled statuses tested; exhaustive malformed-body/error-shape checks pending. | `5d3f36c` |
| `FR-ERR-002` | Visible React states and labelled keyboard actions | `client/src/App.tsx; client/src/styles.css` | AC11 browser walkthrough | NOT VERIFIED on current revision: browser helper unavailable. | — |
| `DR-001` | Public Catalog + authoritative availability | `server/Celd.Api/Features/Catalog/CatalogEndpoints.cs; Data/CeldDbContext.cs` | AC01; Security_headers_readiness_and_asset_uniqueness | PASS (API/DB): seed/item identifiers and duplicate asset constraint checked. | `5d3f36c` |
| `DR-002` | Hashed seeded credentials and role/session records | `server/Celd.Api/Data/; Security/; Features/Authentication/` | Student_identity_cannot_be_spoofed_and_passwords_are_hashed | PASS (DB): provisioned users store verified password hashes, not test plaintext. | `5d3f36c` |
| `DR-003` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `DR-004` | Atomic creation/transition/history transaction | `server/Celd.Api/Features/Reservations/CreateReservation.cs; ReservationTransitions.cs` | AC08 actor/time/UTC/order; AC10 creation/transition rollback | PASS (API/DB): history identity, UTC and transaction atomicity verified. | `5d3f36c` |
| `DR-005` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | DR05; clean-clone process stop/start report | PARTIAL: relationships/history passed both suites; full process restart passed SQLite; hosted deployment replacement also preserved the record (see deployed-smoke.json). | `5d3f36c` (local restart: `ab09afd`) |
| `DR-006` | Reservation + lending handlers / persistent query DTO | `server/Celd.Api/Features/Reservations/; Features/Lending/; Data/` | AC03/AC05/AC06/AC07/AC08/AC09/DR05 | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `NFR-SEC-001` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | AC02/AC05/AC07; API_Requires_csrf | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `NFR-SEC-002` | Authentication; SessionValidator; ASP.NET policies; CSRF | `server/Celd.Api/Features/Authentication/AuthEndpoints.cs; Security/SessionValidator.cs; Program.cs` | API_Requires_csrf; production cookie smoke; historical artifact review | PARTIAL: CSRF passed; live secure-cookie checks passed; historical backup risk disclosed. | `5d3f36c` |
| `NFR-REL-001` | CreateReservation + DB filtered unique index | `server/Celd.Api/Features/Reservations/CreateReservation.cs; Data/CeldDbContext.cs` | AC03/AC04 real SQLite/PostgreSQL race/index | PASS (API/DB): listed automated cases passed on SQLite and PostgreSQL 18.7. | `5d3f36c` |
| `NFR-REL-002` | Atomic creation/transition/history transaction | `server/Celd.Api/Features/Reservations/CreateReservation.cs; ReservationTransitions.cs` | AC10 both providers; clean-clone restart | PARTIAL: atomic rollback passed both; full process restart passed SQLite, hosted deployment replacement also preserved the record (see deployed-smoke.json). | `5d3f36c` (local restart: `ab09afd`) |
| `NFR-USAB-001` | Visible React states and labelled keyboard actions | `client/src/App.tsx; client/src/styles.css` | AC11 keyboard walkthrough | NOT VERIFIED: browser helper unavailable; human check required. | — |
| `NFR-PERF-001` | Local 50/100 response-time benchmark | `tests/Celd.Api.Tests/PerformanceTest.cs` | AC16; docs/evidence/local-*.json | PARTIAL: both measured local providers under 2000 ms; instructor machine approval not independently verified. | `5d3f36c` |
| `NFR-TEST-001` | Feature integration and manual E2E | `tests/Celd.Api.Tests/; docs/TEST_PLAN.md` | LifecycleUnitTests; FeatureIntegrationTests; CI TRX | PASS: 32 tests per provider, revision/environment recorded. | `5d3f36c` |
| `NFR-TEST-002` | Feature integration and manual E2E | `tests/Celd.Api.Tests/; docs/TEST_PLAN.md` | TEST_PLAN manual browser procedure; process/API smoke | PARTIAL: API flow executed; browser E2E/human witness pending. | `5d3f36c` |
| `NFR-TRC-001` | RTM mapped to revision/evidence | `docs/RTM.md` | SRS-ID coverage audit of this matrix | PASS (document): every BR/FR/DR/NFR mapped; limitations explicitly labeled. | `5d3f36c` |
| `NFR-DOC-001` | README; architecture; API; ADR; recovery | `README.md; docs/ADR-001.md; docs/ARCHITECTURE.md; docs/API.md` | Clean checkout; README/API/ADR-002/TEST_PLAN review | PARTIAL: clean checkout build/test/run passed; second-person README setup pending. | `5d3f36c` (local restart: `ab09afd`) |
| `NFR-CI-001` | GitHub Actions build, test, evidence | `.github/workflows/ci.yml` | AC14 runs 46505824821 → 46506341712 | PASS: deliberate failed required test followed by both green provider jobs; npm ci/build/publish. | `5d3f36c` |
| `NFR-DEP-001` | Publish; Dockerfile.vercel; secret config/rollback | `Dockerfile.vercel; README.md` | Approved Vercel target; release-specific live smoke | PARTIAL: release 0b27bc0 passed live smoke and replacement persistence; human witness/recovery drill pending. | `5d3f36c` |

## Acceptance criteria

| ID | Executed verification / remaining limitation | Result | Revision |
|---|---|---|---|
| `AC-01` | API/persistence cases passed; current browser presentation still unverified | PARTIAL | `5d3f36c` |
| `AC-02` | API/persistence cases passed; current browser presentation still unverified | PARTIAL | `5d3f36c` |
| `AC-03` | API/persistence cases passed; current browser presentation still unverified | PARTIAL | `5d3f36c` |
| `AC-04` | Real-provider feature tests; see CI TRX and local per-test evidence | PASS (API/DB) | `5d3f36c` |
| `AC-05` | Real-provider feature tests; see CI TRX and local per-test evidence | PASS (API/DB) | `5d3f36c` |
| `AC-06` | API/persistence cases passed; current browser presentation still unverified | PARTIAL | `5d3f36c` |
| `AC-07` | Real-provider feature tests; see CI TRX and local per-test evidence | PASS (API/DB) | `5d3f36c` |
| `AC-08` | API/persistence cases passed; current browser presentation still unverified | PARTIAL | `5d3f36c` |
| `AC-09` | Real-provider feature tests; see CI TRX and local per-test evidence | PASS (API/DB) | `5d3f36c` |
| `AC-10` | Real-provider feature tests; see CI TRX and local per-test evidence | PASS (API/DB) | `5d3f36c` |
| `AC-11` | Keyboard/loading/empty/error walkthrough blocked by missing browser helper | NOT VERIFIED | `—` |
| `AC-12` | 32 tests/provider executed; browser E2E and human witness outstanding | PARTIAL | `5d3f36c` |
| `AC-13` | Clean clone install/build/test/run and SQLite process restart passed; independent teammate setup outstanding | PARTIAL | `ab09afd` |
| `AC-14` | Required CI failure run 46505824821; corrected green run 46506341712 | PASS | `8d85869 → 5d3f36c` |
| `AC-15` | Approved Vercel release 0b27bc0 passed agent-run live smoke and replacement persistence; human witness outstanding | PARTIAL | `—` |
| `AC-16` | 50 items/100 returned reservations/300 history events: both providers under 2s; local approval unconfirmed | PARTIAL | `ab09afd` |

Mandatory gaps remain acceptance work; optional scaling and operations recommendations are separated in REVIEW_EVIDENCE.md. No blanket production-ready or course-complete claim is made.

Deployed evidence: [deployed-smoke.json](evidence/deployed-smoke.json), revision `0b27bc018443306e129d334ca866209f8c863285`. Browser/human acceptance is still partial.

## Auditoría de cierre Día 7 — 2026-12-04

Ver [auditoría de los 16 criterios](DAY7_AUDIT.md) y [evidencia nueva](evidence/day7-verification.json). Revisión remota auditada: `ea233c213711d69355da7dc618aa3a824b726582`; solo cambia un encabezado README frente a `5627714`. Clon limpio: 32/32 SQLite y frontend build correctos. CI final [46511807433](https://github.com/Sjvr21/CELD-Group4/actions/runs/46511807433): ambos proveedores correctos. No se repitió PostgreSQL local ni smoke completo de producción. SHA desplegado actual no confirmado. Los estados parciales y no verificados anteriores NO se elevan a PASS por esta actualización. AC-15 tiene evidencia histórica en `0b27bc0`, aunque su fila anterior deje la revisión en blanco; todavía falta aceptación final presenciada.

## Extensión local CR-001 — cuota y vencimiento

[CR-001](CR-001.md) añade BR-QUO-001 y BR-EXP-001–003 y su tabla AC-Q01/Q02 y AC-E01–E05. Implementación: ReservationPolicy, CreateReservation, ReservationTransitions; contrato ReservationQueries; frontend App.tsx/api.ts. Evidencia: [policy-verification.json](evidence/policy-verification.json). Perfil D conservado en ADR-003. Esta extensión requiere nueva aceptación humana y verificación de release: la confirmación anterior de Sergio no se reutiliza como prueba de funciones recién añadidas.
