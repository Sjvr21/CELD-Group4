# Engineering review evidence — Group 4 / Profile D

Date: 2026-11-30. Baseline: team-attested approved SRS v1.1.1, original ADR-001,
repository and previous IMPLEMENTATION_STATUS findings. Team reports no newer
feedback and instructor-approved Vercel deployment. No revised ADR/environment
sheet supplied. Architecture evolution is retained in ADR-001 → ADR-002.

## Executed local verification

Tested application revision: `ab09afd9da880e76a0728b4c8246df91b6cfdc31`. A fresh clone checked out this exact commit;
it had no copied node_modules, bin, obj, local database or private configuration.
`dotnet test --configuration Release` passed 32/32 on SQLite and 32/32 on real
PostgreSQL 16.15; zero failures/skips. SDK 9.0.320, macOS Darwin 26.6.2 arm64.
`npm ci` and `npm run build` succeeded in that clone, Node 23.7.0, Vite 6.4.6.
CI uses pinned Node 22.16.0; local Node differs and is not claimed identical.
Machine-specific environment approval has not been independently verified.

Sanitized per-test results/durations and performance output are retained in
[evidence/local-sqlite.json](evidence/local-sqlite.json) and
[evidence/local-postgres.json](evidence/local-postgres.json). Original TRX files
remain under /private/tmp/celd-review-results on the operator's machine; these
paths are temporary, so repository JSON and CI artifacts are the portable record.

AC-04: synchronized independent sessions competing for the same item produce
201 + 409, exactly one active reservation and one creation history event. Direct
insertion also verifies the database unique constraint. AC-10: real provider
triggers force creation/transition history insert failures; persisted state/history
and transition version remain unchanged. Expanded checks verify return denials,
actor identity, UTC, history ordering, identity spoofing and password hashes.

A separate process-level check from the clean clone created a disposable SQLite
file, signed in Student/Staff, reserved, picked up and returned an item, stopped
and restarted the API, and reread the identical returned record with three events.
The session survived; Student pickup was 403, repeated return 409, and protected
access after logout 401. PASS. This was agent-executed, not human-witnessed.
A clean Git clone on this machine is not a second teammate's independent setup.

## Performance scope

The checked-in JSON captures exact clean-clone times for 50 items and 100 returned
reservations (300 history events), after warming catalog and staff-list queries.
Both endpoints passed the 2000 ms bound on both local providers. Earlier final
working-tree runs measured SQLite 1.5/6.5 ms and PostgreSQL 6.5/10.8 ms for
catalog/staff list. Prefer the clean-clone JSON for immutable-revision evidence.
This is one warmed request per endpoint using ASP.NET TestServer, with response
body buffering. It excludes browser rendering, internet latency, cold starts and
sustained load; it is not a production capacity guarantee.

## CI red-to-green evidence

Deliberate failure commit `8d85869` on review/day5-hardening:
[run 46505824821](https://github.com/Sjvr21/CELD-Group4/actions/runs/46505824821).
Both required test jobs failed; PostgreSQL log recorded 1 failed, 32 passed,
0 skipped. The failing assertion was AC14_Deliberate_failure_demonstrates_required_check.
The assertion was removed by `abb9f8b`. Production-matched PostgreSQL 18.7 and
SQLite jobs both passed 32 tests plus build/frontend/publish in
[run 46506341712](https://github.com/Sjvr21/CELD-Group4/actions/runs/46506341712),
revision `5d3f36c667e154fb07fb92d35c3ab816f784d1a8`. The failing commit was
never merged as the final source or deployed to production.

## Security and readiness review

Vite 6.3.5 audit reported one high vulnerability; 6.4.6 audit reported zero.
.NET 9.0.19 transitive cryptography packages had high/moderate advisories; Microsoft
packages updated to 9.0.23 and NuGet audit reported no vulnerable API dependencies.
Audits are point-in-time package-database checks, not a security certification.

Initial PostgreSQL fixture run failed 17 tests during duplicate cleanup; fixed
idempotent disposal and reran successfully. Do not count that failed run as a pass.
Both production deployment gates are configured to match build-test (sqlite) and
build-test (postgres), blocking alias assignment. Both checks imported successful GitHub results for the deployed commit and
production alias assignment succeeded; no bypass or force-promotion was used.
A deliberately blocked production release was not attempted.

## Mandatory gaps and limits

- Browser helper fails to start. Current keyboard/loading/error/visual acceptance
  is NOT VERIFIED. Previous walkthroughs are not substituted for this revision.
- Human witness of acceptance/deployed flow and second-person README setup remain
  pending. A written procedure or agent-run test is not a witness signature.
- Deployed smoke and persistence across replacement passed as recorded below;
  a human-witnessed acceptance session remains pending.
- Production database is PostgreSQL 18.7; local PostgreSQL was 16.15. CI passed against 18.7. Neon scaling/pooling/TLS behavior is not reproduced locally.
- EnsureCreated cannot upgrade schemas. Backup/restore and rollback drills remain
  unperformed; schema changes require an explicit migration/recovery design.
- Old SQLite backup was untracked and demo credentials previously rotated, but the
  file remains in public Git history. A complete historical-secret audit/purge has
  not been performed. Do not claim the history is free of sensitive artifacts.
- The hosted demo uses shared provisioned accounts; do not load real student data.
- Preview deployments have no database; they are not backend acceptance targets.
- Error representation is covered for controlled routes, not every malformed body
  or infrastructure failure. Full production readiness is not asserted.

## Optional recommendations (not new SRS requirements)

Server pagination/load testing for larger datasets; login rate limiting backed by
shared storage/edge controls; automated browser coverage; automated backup restore
drills and alerting; dependency-update automation and image digest pinning. These
have operational benefits and maintenance costs and are not silently added to the
approved product scope.

## Team defense notes

Every member should explain why an availability check alone races, how the partial
unique index prevents double booking, why history belongs in the same transaction,
what the status/version conditional update protects, why session identity overrides
request data, why CSRF is needed with cookies, why SQLite remains local, and what
PostgreSQL CI proves versus what it does not. Be able to locate each rule in the
feature handler, Data/CeldDbContext and tests. Explain the limits above honestly.

## Deployed release verification

Release source `0b27bc018443306e129d334ca866209f8c863285`, Vercel deployment
`dpl_7S2REMXe8vwGUyhxvEfeRxXtM1Hv`, [production](https://celd-group4.vercel.app).
Vercel reported READY with the production alias assigned. Main CI
[46507193236](https://github.com/Sjvr21/CELD-Group4/actions/runs/46507193236)
passed both jobs. Two Deployment Checks imported successful checks for the same
commit (from review-branch run 46507018159); they match by SHA, not branch name.

Agent-executed live smoke passed: three demo-account logins; reserve → pickup →
return; duplicate reservation 409; other Student detail 404; Student pickup/return
403; repeated return 409; returned item available; exactly three history events;
UTC JSON markers; logout revocation; Secure/HttpOnly/SameSite=Lax cookies;
no-store API responses and database readiness 200. Test reservation 5 remains
Returned with its history; equipment was released and test sessions signed out.
No production history was deleted. No credentials were logged or committed.

Existing returned reservation 4 and its three history events were captured before
the production replacement and compared after it: identical. This demonstrates
persistence across a real deployment replacement, not a database outage or disaster
recovery drill. [Machine-readable evidence](evidence/deployed-smoke.json).

A Vercel query for error-level logs over the latest 10 minutes returned zero
records. This is a bounded observation, not permanent monitoring. No log drain,
alerting or restore drill was configured. Documentation commits after this release
may have newer deployment SHAs; the tested application code is unchanged.
