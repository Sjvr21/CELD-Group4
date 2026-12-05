# Auditoría final — CELD Grupo 4 / Perfil D

## Actualización de verificación humana — 2026-12-04

Sergio Velez confirmó en la conversación que completó la verificación humana y que todo estaba correcto en los entornos **local y desplegado**, el 4 de diciembre de 2026 (America/Puerto_Rico).

Procedencia: declaración del integrante, no observación directa del agente. Esta confirmación reemplaza la afirmación general anterior de que no había verificación humana reportada. Confirmación posterior de Sergio: comprobó todos los puntos de la lista consultada: teclado y estados de pantalla, inicio de sesión → reserva → entrega → devolución, rechazo de operación sin permiso, persistencia e instalación siguiendo README. Resultado global informado: correcto. AC-11 y la parte humana de AC-12/13/15 cuentan ahora con confirmación del integrante. No se aportaron capturas, resultados detallados por paso ni SHA probado; no se presume un ensayo de recuperación ni una nueva medición de rendimiento. La vinculación con la revisión final exacta permanece pendiente.

Registro: `docs/evidence/day7-human-verification.json`.


Fecha: 2026-12-04. Auditoría de artefactos y verificaciones puntuales, no declaración de aceptación completa.

## Revisiones y alcance

- Carpeta local al comenzar: `56277149ab1473f7ba2ed2a063e79ee65ed71232`.
- GitHub main consultado y clonado: `ea233c213711d69355da7dc618aa3a824b726582`.
- Diferencia: únicamente el encabezado «Run locally» del README. Aplicación, pruebas y CI sin cambios.
- Smoke completo conservado: `0b27bc018443306e129d334ca866209f8c863285`. La diferencia a `5627714` es documentación/evidencia; no un nuevo hardening.
- No hay una nueva implementación posterior a la presentación del Día 6 en el historial revisado. No atribuir al Día 7 refuerzos ya presentados.
- SRS v1.1.1: aprobación informada por el equipo. El archivo original aún dice «Proposed baseline»; preservar procedencia y adjuntar constancia si está disponible. No se aportó hoja independiente de entorno.

## Evidencia nueva ejecutada

Clon nuevo en `/private/tmp/celd-day7-audit`, sin copiar dependencias ni bases de la carpeta del equipo:

- `dotnet test --configuration Release`: 32 aprobadas, 0 fallos, 0 omitidas, proveedor SQLite. Resumen portable en `evidence/day7-verification.json`; TRX local ignorado por Git.
- `npm ci --no-audit --no-fund` y `npm run build`: correctos. Esto no es auditoría de vulnerabilidades ni prueba visual.
- CI de la revisión exacta `ea233c2`: [46511807433](https://github.com/Sjvr21/CELD-Group4/actions/runs/46511807433), ambos jobs `build-test (postgres)` y `build-test (sqlite)` correctos, incluidos tests, build y publish. Se consultaron estados/pasos; no se descargó el TRX remoto en esta auditoría.
- GET público `/api/health`: respondió `{"status":"healthy"}`. Esto no prueba login, base de datos, persistencia ni SHA desplegado.
- Consultas de deployment y alias mediante la conexión Vercel devolvieron 404. No concluir que el sitio está caído: el endpoint público funciona. Identidad actual del deployment NO CONFIRMADA por esa conexión.
- No se ejecutó un nuevo flujo mutante en producción ni una nueva prueba PostgreSQL local. Se distingue la evidencia CI y la histórica de las ejecuciones nuevas.

## Auditoría AC-01 a AC-16

PASS limitado a la capa indicada; PARTIAL no es aceptación total. No se encontraron fallos en la suite nueva ejecutada; ausencia de prueba no equivale a ausencia de defecto.

| AC | Resultado auditado | Evidencia y cierre necesario |
|---|---|---|
| 01 | PARCIAL | Catálogo/búsqueda/vacío/404 pasan API; verificar presentación y estados en navegador. |
| 02 | PARCIAL | Credenciales inválidas, logout y sesión terminada pasan API; comprobar navegación por rol en navegador. |
| 03 | PARCIAL | Creación Reserved y disponibilidad pasan; confirmar actualización visible entre usuarios. |
| 04 | PASS API/DB | Dos clientes liberados por barrera; 201+409; exactamente un activo y evento. Índice físico probado por inserción directa. SQLite nuevo; PostgreSQL CI y evidencia histórica. |
| 05 | PASS API/DB | Aislamiento de listado, consulta y cancelación ajena; 404 sin mutación. |
| 06 | PARCIAL | Cancelación conserva historial y libera equipo en API; aceptación visual pendiente. |
| 07 | PASS API/DB | Staff pickup y rechazos Student/Visitor cubiertos. No sustituye demostración de interfaz. |
| 08 | PARCIAL | Return libera y permite otra reserva; falta cierre visual presenciado. |
| 09 | PASS API/DB | Transiciones ilegales/repetidas y carrera cancel/pickup; estado+versión impiden sobrescritura. |
| 10 | PASS API/DB | Triggers reales fuerzan fallo de historial: creación no deja registros; transición conserva estado, versión e historial anteriores. |
| 11 | NO VERIFICADO | Teclado, loading, vacío y error no tienen nueva ejecución en navegador. El bloqueo histórico del helper no acredita estado actual. |
| 12 | PARCIAL | Unitarias, integración y negativos ejecutados; falta E2E navegador o procedimiento manual presenciado y documentado. |
| 13 | PARCIAL | Clon limpio nuevo: tests y build frontend correctos. Setup completo siguiendo README por revisor independiente pendiente. Prueba antigua de arranque/reinicio existe, no se repitió hoy. |
| 14 | PASS | Fallo deliberado 46505824821 y corregido 46506341712 registrados; CI final 46511807433 consultado correcto. |
| 15 | PARCIAL | Smoke/persistencia antiguos registrados; faltan SHA de producción actual confirmado y testigo del flujo final. Health solo acredita respuesta del proceso. |
| 16 | PARCIAL | Benchmark ejecutado, incluido en suite nueva. Histórico inmutable: SQLite 1.3/5.6 ms; PostgreSQL 5.6/9.5 ms catálogo/listado, revisión ab09afd. Aprobación del entorno no documentada independientemente. |

El rendimiento mide una petición calentada por endpoint mediante TestServer, con al menos 50 equipos y 100 reservas históricas (300 eventos). No mide navegador, red, carga sostenida ni arranque en frío. PostgreSQL local histórico 16.15; CI 18.7. No tratar esos entornos como idénticos.

Los cinco casos de uso están implementados y tienen pruebas API: UC-001 buscar; UC-002 reservar; UC-003 consultar/cancelar propias; UC-004 pickup; UC-005 return. Aceptación integral de interfaz pendiente para los cinco; no confundir implementación con aceptación.

## Arquitectura original y final

Original, ADR-001:
React → API por módulos Authentication/Catalog/Reservations/Lending → handlers y reglas compartidas → EF Core → SQLite.

Final, ADR-002:
React → misma API por módulos → misma política de transición y transacciones → EF Core → SQLite local o PostgreSQL persistente en Neon. Vercel aloja la aplicación; CI prueba ambos proveedores y los checks condicionan asignación del dominio según evidencia histórica.

No se añadió un ReservationService central ni se convirtió en microservicios. Los módulos comparten proceso, despliegue y base.

Ventajas concretas: localizar una operación por función; reutilizar ReservationTransitions en cancelación/pickup/return; reutilizar sesión/CSRF sin copiar autenticación; probar invariantes con HTTP y persistencia real.
Costos concretos: un cambio incorrecto en ReservationTransitions afecta tres flujos; cada endpoint necesita su permiso; acceso directo a EF acopla handlers al modelo; pruebas de dos motores cuestan más; frontend concentrado en App.tsx; paginación con slice descarga datos completos; publicación de todo el conjunto aunque cambie un módulo.

## Hallazgos y prioridades

| ID | Tipo / prioridad | Hallazgo y acción | Estado |
|---|---|---|---|
| D7-01 | Obligatorio / alta | Cerrar AC-11 y aceptación navegador con pasos, resultados, revisión y testigo. | Pendiente |
| D7-02 | Obligatorio / alta | Vincular SHA final, CI, deployment y smoke presenciado. | CI confirmado; deployment pendiente |
| D7-03 | Obligatorio / alta | Confirmar acceso público de los tres enlaces y setup por revisor sin chat. | Clon remoto/build nuevos correctos; demás pendiente |
| D7-04 | Seguridad / alta | Backup SQLite antiguo permanece en historia según revisión previa; investigar contenido/historia sin exponerlo. Rotación no borra historial. | Auditoría histórica completa pendiente |
| D7-05 | Documentación / media | RTM tiene AC-15 con revisión «—» pese a citar 0b27bc0; distinguir evidencia histórica y final. | Aclarado aquí; no elevar a PASS |
| D7-06 | Evolución / media | No hay hardening nuevo después de Día 6; evaluar y justificar medida o diferimiento con riesgo. | No inventar mejora ni declarar innecesaria sin evaluación |
| D7-07 | Operación / media | EnsureCreated no actualiza esquemas; no hay ensayo de backup/restore. | Plan previo a futuros cambios de esquema |
| D7-08 | Defensa IA / media | Hay decisiones en ADR y conversación, pero no registro curado completo de propuesta/evaluación/corrección. | Preparar ejemplo verificable; no inventar autoría |

Prioridades cualitativas basadas en impacto sobre aceptación y datos, no mediciones de probabilidad. No modificar SRS para ocultar huecos.

## Hardening existente frente a propuestas

Existente: headers no-store/nosniff/referrer, readiness de tabla, UTC para SQLite, dependencias actualizadas, pruebas PostgreSQL, checks CI. Beneficios y costos están en ADR-002. Los audits de dependencias son observaciones históricas, no certificación vigente.

Compatibles a evaluar: throttling de login, paginación servidor, monitorización, pruebas navegador y recuperación. Elegir según riesgo; probar efectividad y regresión. No implementados en esta auditoría.

Cambios de producto que requieren aprobación: cuotas, vencimientos, multas, mantenimiento, listas de espera. AC-04 prueba competencia por UN equipo; no demuestra cuota por Student sobre equipos distintos. Una cuota requiere su propio control atómico y pruebas. Rate limiting no evita monopolización lenta; cuotas no protegen por sí solas recursos de cómputo.

## Qué falta para cerrar

1. Elegir y registrar SHA final de entrega; estos documentos locales aún no son un release publicado.
2. Confirmar deployment de ese SHA y ejecutar flujo presenciado con un negativo, historial y persistencia.
3. Documentar teclado y estados loading/vacío/error, sin mostrar cookies ni tokens.
4. Revisor independiente sigue README; registrar entorno y resultados reales.
5. Evaluar riesgos Día 6 y justificar una mejora compatible o su diferimiento; no añadir políticas nuevas sin aprobación.
6. Completar enlaces públicos, notas de release y evidencia IA. No leer el guion durante clase.

Fuentes: SRS-v1.1.1.md; RTM.md; ADR-001/002; REVIEW_EVIDENCE.md; IMPLEMENTATION_STATUS.md (histórico); TEST_PLAN.md; README; .github/workflows/ci.yml; tests/Celd.Api.Tests; Features/Reservations; client/src/App.tsx; JSON en docs/evidence. El registro de hallazgos previo está distribuido entre IMPLEMENTATION_STATUS y REVIEW_EVIDENCE, no en un archivo separado titulado Review Findings Log.

## Actualización posterior — implementación local CR-001

Tras esta auditoría, el usuario informó aprobación del cliente y pidió cuota de 3 y vencimiento de 3 días. Se implementó localmente; ver CR-001, ADR-003 y evidencia de política. Esto es evolución aprobada del producto, no meramente hardening compatible con el SRS original. Las afirmaciones anteriores de «no hay cambios nuevos» describen la revisión ea233c2, no este árbol de trabajo. CI/deployment y aceptación humana previos no acreditan esta extensión.
