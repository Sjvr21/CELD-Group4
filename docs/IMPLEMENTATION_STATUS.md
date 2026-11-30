# Estado de implementación y verificación — CELD Grupo 4

**Grupo / perfil:** Grupo 4, perfil D — módulos y handlers por funcionalidad.  
**Referencia:** CELD SRS v1.1.1 (`docs/SRS-v1.1.1.md`), que aún figura como *"Proposed baseline — instructor approval required"*.  
**Actualizado:** 15 de noviembre de 2026.  
**Estado general:** Implementación del backend y frontend compilada; pruebas automatizadas aprobadas en CI. **Aceptación integral pendiente** de validación manual, despliegue y ciertos criterios adicionales.

**Decisión actual de base de datos (Grupo 4, 30-nov-2026): SQLite aprobado por el equipo** como proveedor relacional de CELD con EF Core. No se requiere cambiar el proveedor: AC-04/AC-10 ya están basados en SQLite real. Esta confirmación del grupo no sustituye la hoja formal del entorno, aprobación del SRS o despliegue por el instructor.

**Preparación para despliegue en Vercel (30-nov-2026):** se añadió `client/vercel.json` para Vite y [VERCEL_DEPLOYMENT.md](VERCEL_DEPLOYMENT.md) con instrucciones para React en Vercel y API ASP.NET/SQLite en un host independiente con volumen persistente. También se agregó protección de `Cache-Control: no-store` para `/api` y una prueba de regresión. **El deploy aún no ha ocurrido; AC-15 pendiente**. El test nuevo debe registrarse con la ejecución CI del commit correspondiente.

## Actualización de auditoría — 30 de noviembre de 2026 (rama PR #1)

**Evidencia ejecutada más reciente para el cambio de seed:** [CI verde 33/33 — run 46471276449](https://github.com/Sjvr21/CELD-Group4/actions/runs/46471276449), SHA `2adfe91e3ec5e553aff9db4012c3617a3dce1f48`: **33 aprobadas / 0 fallidas / 0 omitidas**, pruebas en SQLite real; nueva prueba `DR02_Fresh_database_refuses_missing_required_student_passwords`. `DbInitializer.AddUser` ahora falla de forma explícita cuando faltan contraseñas iniciales de las cuentas requeridas; no cambia las contraseñas de usuarios existentes. No confundir este SHA con el último commit de documentación/revisión.

El contenido histórico del **15-nov-2026** se conserva más abajo para trazar la evolución de evidencia; no representa ya la última ejecución conocida. La arquitectura original **Profile D** se mantiene en [ADR-001](ADR-001.md); [ADR-002](ADR-002.md) documenta la estrategia de concurrencia e historial atómico sin cambiarla.

| Componente / criterio | Resultado observado | Evidencia y límite |
|---|---|---|
| Build, pruebas automáticas y publicación | **32 aprobadas / 0 fallidas / 0 omitidas**, ASP.NET Core + React compilados y artefactos cargados | [GitHub CI #46470612477](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470612477), código de PR SHA `77836ae6f713f170bf933697052c30af0b82bc13`; commit final por validar |
| AC-04 / BR-RES-002 / NFR-REL-001 | **Verificado en SQLite real**: dos Student simultáneos, un 201, un 409, un activo; índice UNIQUE | `FeatureIntegrationTests.cs`, AC04 |
| AC-05 / BR-AUT-002 | **Verificado**: detalle/cancelación ajenos 404 y sin mutación | AC05 |
| AC-07 / BR-AUT-003 | **Verificado en PR**: nuevo test rechaza Student/Visitor en `return` y cola Staff, además de pickup existente | `AC07_Student_and_visitor_cannot_return_or_open_staff_queue` |
| AC-09 / BR-RES-003/006 | **Verificado**: transiciones inválidas y carreras sin segundo evento exitoso | AC09 + unit tests |
| AC-10 / BR-RES-004 / NFR-REL-002 | **Verificado con SQLite real**: trigger falla History insert y transacción revierte | Dos AC10 |
| DR-004 / FR-RES-007 | **Parcial adicional**: nuevo test confirma actor, secuencia y estados históricos; UTC en entorno desplegado por comprobar | `DR04_History_has_correct_actor_status_and_chronological_order` |
| AC-14 / NFR-CI-001 | **Rojo→verde ejecutado**: prueba fallida deliberada removida, luego 32/32 aprobadas | [Rojo #46470316207](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470316207) / [verde #46470582436](https://github.com/Sjvr21/CELD-Group4/actions/runs/46470582436) |
| CI y Docker | **Actualizados en PR**: `npm ci`, TypeScript check, guard de checkout limpio y bases SQLite rastreadas | Requiere verificar run verde del último commit |
| Respaldo SQLite versionado | **Eliminado del árbol actual de PR**, patrones en .gitignore | **No** se eliminó de commits públicos anteriores; revisar historia y posible exposición |
| AC-11/12/13/15/16 | **No aceptación global acreditada**: navegador, testigo E2E, auditoría README, host/reinicio y tiempos locales | El equipo informó que funciona; faltan evidencias fechadas, URL/entorno y SHA verificables |

**Estado de producción:** **NO APROBADO / AC-15 pendiente.** El SRS incluido aún figura como *"Proposed baseline — instructor approval required"* y falta la hoja de entorno y configuración del destino aprobado. La compilación, `dotnet publish`, tests integrados y testimonio de uso no equivalen a una operación desplegada y presenciada.

**Análisis detallado:** [RELEASE_READINESS_2026-11-30.md](RELEASE_READINESS_2026-11-30.md); [RTM actualizado para PR](RTM.md). La rama de revisión no se debe fusionar hasta confirmar CI verde en el HEAD final y completar revisión de seguridad/documentación.

---

## Verificación histórica — 15 de noviembre de 2026

## 1. Evidencia ejecutada y reproducible

| Elemento | Implementación disponible | Estado observado | Evidencia |
|---|---|---|---|
| Backend C# / ASP.NET Core / EF Core | `server/Celd.Api/`, módulos de Authentication, Catalog, Reservations y Lending | **BUILD APROBADO EN CI**: 0 advertencias, 0 errores | [CI 15-nov-2026](https://github.com/Sjvr21/CELD-Group4/actions/runs/43771404293) |
| Frontend React / TypeScript / Vite | `client/src/` | **BUILD APROBADO EN CI**: `npm run build` finalizó correctamente; no prueba por sí solo la interfaz en navegador | [CI 15-nov-2026](https://github.com/Sjvr21/CELD-Group4/actions/runs/43771404293) |
| Pruebas unitarias del ciclo de vida | `tests/Celd.Api.Tests/LifecycleUnitTests.cs` | **EJECUTADAS EN CI** dentro de la suite: casos legales e ilegales incluidos | [Pruebas](https://github.com/Sjvr21/CELD-Group4/blob/main/tests/Celd.Api.Tests/LifecycleUnitTests.cs); [CI](https://github.com/Sjvr21/CELD-Group4/actions/runs/43771404293) |
| Pruebas de integración HTTP y SQLite | `tests/Celd.Api.Tests/FeatureIntegrationTests.cs`, `TestApp.cs` | **EJECUTADAS EN CI** con SQLite real en archivo temporal; casos positivos y negativos incluidos | [Pruebas](https://github.com/Sjvr21/CELD-Group4/blob/main/tests/Celd.Api.Tests/FeatureIntegrationTests.cs); TRX del CI |
| AC-04: reservas concurrentes e índice físico | Dos clientes Student autenticados, acceso simultáneo al mismo Item; índice único filtrado SQLite | **VERIFICADO EN CI**: una respuesta 201, otra 409; un activo persistido; inserción directa duplicada rechazada | `AC04_Concurrent_http_requests_real_sqlite_at_most_one_active`; `AC04_Physical_unique_index_prevents_bypassing_handler` |
| AC-05: privacidad de reservas | Consulta/cancelación ajena y aislamiento de `/mine` | **VERIFICADO EN CI**: acceso ajeno rechazado con 404 y sin mutación | `AC05_Ownership_isolated_student_cannot_read_or_cancel_other` |
| AC-07/08: operaciones Staff | Cola Staff, pickup y return | **VERIFICADO EN CI PARA RUTAS PROBADAS**: Student/Visitor denegados en pickup; retorno válido; falta test negativo específico de return sin Staff | `AC07_Only_staff_can_pick_up_and_queue_filters_by_status`; `AC08_Return_releases_and_new_reservation_succeeds` |
| AC-09: transiciones no válidas/concurrentes | `ReservationLifecycle` y actualizaciones condicionales de status/version | **VERIFICADO EN CI**: transición inválida o repetida 409 y una sola transición aceptada durante carrera | `AC09_Invalid_repeated_and_stale_transitions_do_not_append_history`; `AC09_Concurrent_cancel_and_pickup_only_one_transition_commits` |
| AC-10: fallos forzados de HistoryEvents | Transacciones de creación y de cambio de estado; trigger SQLite de error | **VERIFICADO EN CI**: rollback impide una Reservation o transición sin HistoryEvent | `AC10_Forced_history_insert_failure_rolls_back_status_change_real_sqlite`; `AC10_Forced_creation_history_failure_leaves_no_partial_reservation` |
| DR-005: persistencia de registros | Entidades y eventos consultados desde otro DbContext | **PARCIAL**: la prueba reabre el contexto EF; **no** equivale a reiniciar el proceso de aplicación | `DR05_Records_persist_across_dbcontext_reopen` |
| AC-16: 50 Items / 100 reservas históricas | `tests/Celd.Api.Tests/PerformanceTest.cs` | **PARCIAL**: prueba automatizada pasó en CI; faltan mediciones y condiciones documentadas en equipo local aprobado por docente | `AC16_Fifty_items_and_hundred_historical_reservations_meet_two_second_bound` |
| Prueba anti-CSRF | `Program.cs`, `api.ts`, `FeatureIntegrationTests.cs` | **VERIFICADA EN CI para endpoints probados**: POST sin token recibe 400 | `API_Requires_csrf_on_all_mutating_requests_even_login` |
| GitHub Actions CI | `.github/workflows/ci.yml` | **RUN VERDE OBSERVADO**: 30 aprobadas, 0 fallidas, 0 omitidas; compilación y publicación completas | [Última ejecución examinada](https://github.com/Sjvr21/CELD-Group4/actions/runs/43771404293) |
| Artefactos de prueba y publicación | `celd-test-evidence`, `celd-publish` | **GENERADOS EN CI**: TRX, revisión/entorno y binarios publicables | [Artefactos de la ejecución](https://github.com/Sjvr21/CELD-Group4/actions/runs/43771404293) |

### Resumen verificable de GitHub Actions

- **Ejecución más reciente examinada:** [run 43771404293](https://github.com/Sjvr21/CELD-Group4/actions/runs/43771404293), 15-nov-2026 UTC, conclusión **success**.
- **SHA de esa ejecución:** `28ecf10345283b32fcd3d721b5eea61a3b8b2723` (actualización del RTM, sin cambios del código de aplicación).
- **SHA de implementación ya probado previamente:** `609eb14dd390368bf49d14895d24a7822d6b092b`, también con [CI verde del 8-nov-2026](https://github.com/Sjvr21/CELD-Group4/actions/runs/42527446677).
- **Entorno CI registrado:** GitHub Actions `ubuntu-24.04`, .NET SDK `9.0.300`, Node `22.16.0`, EF Core + SQLite file-backed en pruebas.
- **Comando:** `dotnet test tests/Celd.Api.Tests/Celd.Api.Tests.csproj --configuration Release --logger 'trx;LogFileName=celd-tests.trx' --results-directory TestResults`.
- **Resultado de test (15-nov):** `Passed: 30; Failed: 0; Skipped: 0; Total: 30`.
- **Resultado de build:** backend, frontend Vite y `dotnet publish` correctos.
- **Evidencia retenida:** artefacto `celd-test-evidence` con `TestResults/celd-tests.trx` y `artifacts/revision.txt`; artefacto `celd-publish` con archivos compilados. La publicación de artefactos **no prueba despliegue**.

## 2. Verificaciones pendientes o incompletas

| Comprobación / ID | Estado | Acción necesaria |
|---|---|---|
| AC-11 / `FR-ERR-002` / `NFR-USAB-001` | **PENDIENTE** | Ejecutar y documentar navegador real: teclado, etiquetas, errores, carga, vacío, mensajes y foco. |
| AC-12 / `NFR-TEST-002` | **PARCIAL** | Automatización y TRX sí ejecutados; falta demostración E2E presenciada de reservar → pickup → return y ruta negativa. |
| AC-13 / `NFR-DOC-001` | **PENDIENTE** | Verificar setup desde un clon nuevo; actualizar README y documentación restante para reflejar CI ejecutado. |
| AC-14 / `NFR-CI-001` | **PARCIAL** | CI verde observado, pero falta prueba deliberada de error (rojo) seguida de corrección (verde). Cambiar `npm install` a `npm ci` aprovechando el `client/package-lock.json` existente. |
| AC-15 / `NFR-DEP-001` | **PENDIENTE** | Despliegue a destino autorizado, autenticación, workflow completo, HTTPS, reinicio, recuperación, URL y SHA. |
| AC-16 / `NFR-PERF-001` | **PARCIAL** | Guardar tiempos/condiciones de 50 Items y 100 históricos en el equipo local autorizado. |
| `NFR-REL-002` / `DR-005` | **PARCIAL** | Verificar persistencia después de reiniciar el proceso completo, no solo DbContext. |
| `BR-AUT-003` | **PARCIAL** | Añadir prueba negativa directa de retorno por Student y Visitor. |
| `FR-RES-007` / `DR-004` | **PARCIAL** | Afirmar explícitamente orden, actor y UTC de todos los HistoryEvents. |
| Aprobación de SRS y del entorno | **PARCIAL** | **SQLite confirmado por Grupo 4**. Aún falta constancia formal de la aprobación del SRS, versiones SDK/Node y destino de despliegue por el instructor. |

## 3. Riesgos y mejoras de ingeniería identificadas

1. **Archivo de base de datos versionado:** el repositorio público contiene `server/Celd.Api/celd.db.backup-20261108-103502`. Puede incorporar información sensible; analizar contenido y exposición, retirar de Git, evaluar limpieza del historial y rotación de secretos si procede. Actualizar `.gitignore` para excluir futuros `*.db.backup*`.
2. **Documentación desfasada:** `README.md` todavía indica que los tests no se ejecutaron; debe alinearse con esta evidencia.
3. **Dependencias de Node:** el flujo CI usa `npm install`, aunque existe `client/package-lock.json`; `npm ci` ofrecería mayor reproducibilidad.
4. **Cambios de esquema:** `DbInitializer.cs` usa `EnsureCreatedAsync`. Para evolucionar el esquema, planificar migraciones EF Core aprobadas.
5. **Pruebas vs aceptación:** el éxito de CI acredita ejecución de los checks presentes; no sustituye una revisión de producto, pruebas manuales ni despliegue verificado.

## 4. Conclusión para defensa del Día 4

La arquitectura Profile D está implementada y las verificaciones automatizadas esenciales se han ejecutado con éxito contra ASP.NET Core y SQLite real. En particular, AC-04 (competencia y reserva única), AC-05 (aislamiento entre Students), AC-07 a AC-09 (permisos y transiciones) y AC-10 (atomicidad de historial) cuentan con evidencia de pruebas aprobadas en CI. El equipo **no** declara aceptación global completa: quedan pruebas de interfaz, evidencia E2E presenciada, CI rojo→verde, aprobación del entorno y despliegue/reinicio.

**Matriz asociada:** [RTM actualizado](https://github.com/Sjvr21/CELD-Group4/blob/main/docs/RTM.md).  
**Control de versiones:** esta actualización documenta evidencia existente. Cualquier ejecución posterior a este commit requiere un nuevo SHA y run URL; no se considera probada automáticamente.
