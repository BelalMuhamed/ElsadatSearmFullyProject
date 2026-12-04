# Sadat Searm ERP — Project Context
_Last updated: 2026-12-04 (FE-S4 done) · Read this first in any new session · Update it with `/handoff` at the end of every session._

## Checkpoint (overwrite after every small part — see "Checkpoints" in CLAUDE.md)
- **Step:** M1-S4 «جاري». Parts 1–4 and 5a of 7 done.
- **Done in this step:** decisions D77–D81 (`169e61a`, `6a5d966`; F17-S1 row added before M13-S1 for WhatsApp). ✅ Part 1 (`4fec8c0`): `AuditedAttribute.Only`, `AuditEntriesInterceptor.DiffedColumnsOf`, `AuditAreas.Users`, `ApplicationUser` audited on 6 columns (`PermissionCategoryId` left out; contract §3.3 updated), `AuditedColumnsTests` (8). ✅ Part 2 (`107e076`): `GET /api/users` + `GET /api/users/export` — `Application/DTOs/Users/UserListDtos.cs` (`UserFilters`, `UserListQuery`, `UserExportQuery`, `UserExportColumns`, `UserListItemDto` with `deleted`, `UserListResult`), `Application/Services.contract/Users/IUserAdminService.cs`, `Infrastructure/Services/Users/UserAdminService.cs`, `Infrastructure/Services/Users/PasswordResetPayload.cs` (`{"userId":"…"}`, Prefix/Suffix for the query), `UsersController`, `Program.cs`, keys `Users.*`, `UserType.*`, `UserStatus.*`, `User.SuperAdmin`, `User.DeletedReason`, `Export.UnknownColumn`. e2e `scratchpad/py/e2e_s4_p2.py` 30/30. ✅ Part 3 (`0fe5489`): `POST /api/users/{id}/suspend|reactivate|revoke-sessions` in `UserAdminService` (one save: status/reason/who/when, refresh tokens revoked, new `SecurityStamp`, `AuthAuditLogs`, `Audit.SessionsRevoked` event); `Application/DTOs/Users/UserAccountDtos.cs` (`SuspendUserRequest`); new keys `User.CannotSuspendSelf/CannotSuspendSuperAdmin/SuperAdminOnly/AlreadySuspended/NotSuspended/DeletedInModule/SuspendReasonRequired/Suspended/Reactivated/SessionsRevoked`, `Audit.SessionsRevoked` (contract §2.3/§3.1 updated); deleted `AuthController.RevokeSessions`, `IUserSessionService`, `UserSessionService` (+ ServiceManager/Program), keys `Permission.SessionsRevoked`, `Auth.RevokeSessionsFailed`. e2e `scratchpad/py/e2e_s4_p3.py` 32/32, p2 re-run 30/30. ✅ Part 4 (`630acc1`): `ApprovalCard.Link` = `ApprovalLink(Kind, Id)` + `ApprovalLinkKind.User` (D78) through `ApprovalItemDto`/`ApprovalDetailsDto`; `IApprovalHandler.SubmittedNotificationAsync` (default null = engine text) + `ApprovalNotificationText`; `Infrastructure/Services/Users/PasswordResetHandler.cs` (card «{name} · نسي كلمة المرور», «بيدخل بـ {login}», blocked + link; approve → 409 `PasswordReset.UseUserPage`; `Notification.PasswordResetRequested`); `POST /api/auth/forgot-password` (`PasswordResetService`, `IPasswordResetService`, `ForgotPasswordRequest`, rate-limit policy `AuthController.ForgotPasswordRateLimit` 5/15 min, ≥1 s answer, `AuthEventType.PasswordResetRequested = 14`); `Infrastructure/Services/AuthServices/UserIdentifier.cs` shared with login; `POST /api/users/{id}/temporary-password` (`UserAdminService.CreateTemporaryPasswordAsync`, `Application/Common/TemporaryPassword.cs`, `TemporaryPasswordDto`, closes pending request Approved, lifts lockout, `AuthEventType.TemporaryPasswordCreated = 15`, event `Audit.TemporaryPasswordCreated` note `#id`); `pendingPasswordReset` (`PendingPasswordResetDto`) on screen 11; `TemporaryPasswordTests` (3). e2e `scratchpad/py/e2e_s4_p4.py` 42/42 + cleanup (needs a freshly started API: forgot limit), p2 30, p3 32, M1-S3 p7 22. ✅ Part 5a (`a3feced`): `Domain/Entities/Users/UserPreferences.cs` + `Domain/Enums/PreferenceEnums.cs` (`ThemePreference`, `DigitStyle`; `PaperSize` reused); `AppDbContext` config (char(2) `Language`, tinyint enums, FK NoAction); migration `20261204131850_M1UserPreferences` (create table → copy `PreferredLanguage = 'en'` → drop column; Down reverses); `ApplicationUser.PreferredLanguage` removed; `AuthenticationService.BuildResponseAsync` reads the language from preferences; `LocalizationService` claim fallback removed; `IMeService`/`MeService` + `Application/DTOs/Users/MeDtos.cs` + `GET/PUT /api/me/preferences` (partial PUT, enums by name, `lastPaperByDocument` keys = `DocumentType` names, values `A4`/`A5`, `dashboardLayout` object/array ≤2000); `BaseApiController.HandleResult` now localizes field-error keys (fixes M1-S3 `PermissionCategoryService` rowVersion error too); keys `Common.InvalidValue`, `Preferences.Saved`. e2e `scratchpad/py/e2e_s4_p5a.py` 27/27. Migrations: run `dotnet ef … --configuration Release` (Debug bin is locked by Belal's API).
- **In progress / next part:** part 5b — `MeController`: `GET /api/me` (`{ id, fullName, userName, phoneNumber, email, userType, categoryName, isSuperAdmin, department, lastLoginAt }`; department = `Employee.Department.Name` via `Employee.UserId`), `PUT /api/me` (`{ userName, phoneNumber, email }`, 409 `User.UserNameTaken/PhoneTaken/EmailTaken`, userName/phone change → new stamp + revoke refresh tokens → `{ signedOut }`; email stays required because `RequireUniqueEmail`), `PUT /api/me/password` (`[AllowWhilePasswordChangeRequired]`, `{ currentPassword, newPassword, client?, rememberMe? }` — client/rememberMe added because the `sr_rt` cookie (Path=/api/auth) doesn't reach /api/me; 400 `Auth.WrongPassword`; Identity password errors mapped to keys; clears `MustChangePassword`, new stamp, revokes all refresh tokens, issues a new session via `IAuthenticationService.ChangePasswordAsync` → `Auth.PasswordChanged`; move cookie helpers from `AuthController` to `AlSadat-Seram.Api/Authentication/RefreshCookie.cs`). Move `UserAdminService.EndSessionsAsync` into a shared helper. Delete `ProfileController`, `ProfileService`, `IProfileService`, `Application/DTOs/Profile/*`, `Application/Mappings/ProfileMappings.cs`, `ServiceManager.ProfileService`. Switch `e2e_s4_p4.py` cleanup to `PUT /api/me/password`. Then parts 6–7.
- **Uncommitted changes:** `Frontend/sadat-erp/angular.json` (Belal's — leave it). Build 0 errors, tests 210/210 (2026-12-04).
- **Decisions taken in this step:** D77 (b) IsDeleted users shown as suspended with a fixed reason, reactivate disabled; D78 (a) approval card link = `{ kind, id }`; D79 (a) forgot-password answers after a fixed minimum time (~1 s); D80 (a) all 7 parts in M1-S4; D81 (a) WhatsApp later as a system channel before M13.
- **Gotcha:** the API runs on Belal's PC and locks `bin`: build/test with `--artifacts-path <scratchpad>/artifacts`. `dotnet run` without a launch profile is Production → old DB; use `--launch-profile http`. `appsettings.json` (untracked) has `DurationInMinutes: 5`. e2e scripts (`scratchpad/py/e2e_p*.py`) hit the global rate limit (100/min): run them ≥62 s apart.
- **Open questions:** Hosting: Belal mentioned Huawei Cloud Egypt instead of Azure — not decided, revisit at the deploy session. `company.json` `TaxCard` = "14" (VAT rate?) — Belal to correct. Draft vs confirm numbering — decide in M6/M7.

## Overview
ERP for Sadat Searm (sanitary-ware / plumbing products manufacturer & distributor): sales/purchase invoices, stock & warehouses,
treasury & journal entries, HR (employees, attendance, leaves, loans, payroll, deductions),
sales reps, merchants/distributors, plumbers loyalty (inspection → points → coupons → gifts/cash).
Phase: **backend refactor to serve the new UI** (the new UI in `Docs/` is the source of truth; the old Angular app is dropped).
Plan: `Docs/docs/refactor/PLAN.md` (online original: https://claude.ai/artifact/BbH94DNQysKSDn5vQnkR6w).

## Stack
- Backend: .NET 10 (`net10.0`, nullable on — since F1-S1), ASP.NET Core, EF Core 10.0.15 code-first, SQL Server,
  ASP.NET Identity + JWT bearer + refresh tokens, no AutoMapper (D19), no FluentValidation (removed F1-S1), QuestPDF,
  ClosedXML/EPPlus/ExcelDataReader. Target after F1: **.NET 10 LTS**.
- Frontend: Angular 17.3 (old, `New folder (6)/AlsadatUi`) — to be rebuilt per the redesign, module by module.
- Infra: Azure (prod, decided 2026-10-22); Redis = Azure Managed Redis in prod, local Docker/WSL in dev. `publish/` folder in the backend is stale build output (see F0). No CI found yet.
- Single repo `BelalMuhamed/ElsadatSearmFullyProject`, working branch `fix/backend`, PRs to `main`.

## Layout
- Backend solution: `New folder (5)/AlSadat-Seram/AlSadat-Seram-Project/AlSadat-Seram/AlSadat-Seram.slnx`
  - `Domain` → `Application` (`Services.contract/*` interfaces, DTOs) → `Infrastructure`
    (`Data/AppDbContext`, `Data/DbInitializer`, `Services/*`) → `AlSadat-Seram.Api` (controllers).
  - `Tests/Application.UnitTests`
- Frontend (old, dropped): `New folder (6)/AlsadatUi`
- Docs: see the paths table in `CLAUDE.md` (plan, step briefs, UI contract, screenshots, requirements).

## Architecture & conventions (backend, observed)
- Onion/Clean: dependencies point inward; DTOs only, never entities.
- Services return `Domain.Common.Result<T>`; no business exceptions.
- Controllers inherit `BaseApiController` and return `HandleResult(result)`, which resolves
  `MessageKey` via `ILocalizationService` and returns `StatusCode((int)result.StatusCode, result)`.
  (30 of 33 controllers don't follow this yet — each one is rewritten in its module, D26.)
- Messages are localization keys (`Result<T>.SuccessKey/FailureKey`) defined in
  `Infrastructure/Services/LocalizationServices/LocalizationResources.cs` as `(ar, en)` tuples.
- Response shape (the `Result<T>` serialized as-is):
  ```json
  { "isSuccess": true, "message": "...", "messageKey": "...", "statusCode": 200, "data": {}, "errors": null }
  { "isSuccess": false, "message": "...", "messageKey": "Common.ValidationFailed", "statusCode": 400, "data": null,
    "errors": { "field": ["..."] } }
  ```
  Paged-list shape: 4 different shapes today → `PagedResult<T>` (F2-S1), adopted module by module (D26). Framework errors: same envelope since F2-S1.
- Services are reached through `IServiceManager` (lazy-constructed in
  `Infrastructure/Services/ServiceManager.cs`); some auth services are also DI-registered in
  `Program.cs` and injected directly into controllers. **Decision D2: keep this pattern.**
- Repository + UnitOfWork for domain data; auth services use `AppDbContext` + `UserManager` directly.
- Permissions today: code-defined constants per area (e.g. `Domain/Common/EmployeePermissions.cs`),
  aggregated in `Domain/Common/PermissionCatalog.cs`. `Program.cs` registers one policy per code;
  `DbInitializer.SeedPermissionCatalogAsync` upserts by code at startup (never deletes).
  Use `[Authorize(Policy = XPermissions.Y)]`, never a literal string. Every permission is currently a JWT claim → replaced by D3 in M1.
- How to run: `dotnet build AlSadat-Seram.slnx` (built clean, 0 errors on 2026-10-21).
  Connection string name: `ConnectionStrings:con`. Secrets in user secrets.

## Architecture & conventions (frontend, target)
- Standalone, feature-based folders, smart containers + dumb UI components, signals, no nested
  subscribes, no `any`, services only talk to the API.
- Design rules (RTL, gold usage, colours, fonts, icons): `Docs/docs/ui/README.md`.

## Domain & business rules
- Confirmed: plumber gift balance is in coupons, not money; sales reps have no fixed hours (no
  lateness/hour deductions); dashboard has profit/expense cards + top reps by collection.
- Unconfirmed — ask before hard-coding: 60 points = 1 coupon; cash coupon 1,200 EGP; mixed
  coupon 900 EGP + stars; gifts priced in coupons; VAT 14% (D10); commission tiers; 2026 Eid dates.

## Decisions
| Date | Decision | Why | Alternatives considered |
|---|---|---|---|
| (before 2026-10-21) | Auth redesign: refresh-token sessions, security-stamp snapshot check, code-defined permission catalog upserted at startup | per commits `ef38c16`…`d650cbb` | — |
| 2026-10-22 | **D0** No live data → fresh baseline migration | avoids data-migration scripts | incremental migrations + transfer scripts |
| 2026-10-22 | **D1** Upgrade to .NET 10 LTS (F1) | .NET 9 support ends 10 Nov 2026 | stay on 9 |
| 2026-10-22 | **D2** Keep `ServiceManager` + `GenericRepository` | consistency with existing code | feature-folder services; MediatR (commercial) |
| 2026-10-22 | **D3** Permissions cached per user in Redis via `HybridCache`; token = userId + SecurityStamp; permission change evicts cache (no logout); stamp change (password/deactivate/lock/logout-all) kills sessions; TTL 5 min; Redis down → DB | instant effect, small token | all claims in token; bitmask claim |
| 2026-10-22 | **D4** One `ApprovalRequests` table + handler per type | reject-with-reason, bulk approve, notify written once | per-module statuses + SQL view |
| 2026-10-22 | **D9** Dotted account codes (`1.1.3`) with numeric sort | matches stories | fixed-width numeric codes |
| 2026-10-22 | Hosting on Azure; dev local | — | — |
| 2026-11-17 | **D16** Roles removed entirely in M1; until then only super_admin creates/edits an Admin (C1) | system not in production | role allow-list; fixed role per user type |
| 2026-11-17 | **D17** Customer initial password = phone + first letter of name; phone required + unique + login id; forced change at first login (claim `must_change_password` until M1 column) | no shared password | no login until activation; random one-time password |
| 2026-11-17 | **D18** Finish the uncommitted revoke-sessions work in F0-S1 | needed for M1/D3 | park for M1; drop |
| 2026-11-17 | **D19** Remove AutoMapper; hand-written mapping in `Application/Mappings` | 12.0.1 has a high-severity DoS advisory; only 1 map really used | commercial v15/16; keep 12.0.1 |
| 2026-11-17 | **D20** Migrations applied at API startup in every environment (`MigrateAsync()` before the seed) | one way everywhere; EF Core 9+ locks the DB during Migrate so parallel instances are safe | manual `database update`; auto in Development only + pipeline in prod |
| 2026-11-25 | **D21** Database never cascades deletes: every `Cascade` FK becomes `ClientCascade` in `AppDbContext.DisableDatabaseCascades`, except `UserPermissions` ×2 and `Permissions`→`Modules` | same schema as the old DB (its migration was hand-edited to `NoAction`); no financial/stock rows deleted by accident; no service changes | fix `PointTransactions` only (38 cascades); `Restrict` everywhere (breaks journal-entry editing) |
| 2026-11-25 | **D22** Failures carry `code` (= message key, or a general code per status) and `traceId` | no second catalog; the UI shows `ERR-<status>` + time | numbered codes; status only |
| 2026-11-25 | **D23** One `PagedResult<T>` (`items, page, pageSize, totalCount, totalPages`), query `page`/`pageSize`, max page size 100 | one shape for every table; exports go through F10 | keep `PagedList`; 500 / no limit |
| 2026-11-25 | **D24** `ex.Message` in services is removed when each module rewrites its service | those services are rewritten anyway | rethrow now; generic message now |
| 2026-11-25 | **D25** `PendingModelChangesWarning` is no longer ignored | a forgotten migration stops startup instead of failing later | keep ignoring it |
| 2026-11-25 | **D26** F2-S2 cancelled: each module reviews its controllers and rewrites only what its screens need; the rest are deleted | a bulk move would touch code that is rewritten or deleted later | move all 30 controllers in F2-S2 |
| 2026-11-26 | **D27** Legacy `CreateBy`/`UpdateBy`/`DeleteBy` (+ dates) are filled by name from the token in `AuditFieldsInterceptor`, the client can't set them; new entities use `IAuditedEntity`; names are unified per module | closes C7 now without touching 18 services | rename all 23 entities now; new entities only |
| 2026-11-26 | **D28** `AuditEntries`: one row per change (user id + name at the time, UTC time, area, action, entity, reference, JSON before/after) + optional service events via `IAuditTrail` | matches screen 78 (field before → after and sentences) | one row per field; manual events only |
| 2026-11-26 | **D29** Auditing is opt-in with `[Audited]`; F3-S1 marks `Products` and `Supplier`, each module marks its own | no tokens/salaries in the log | everything automatic; none yet |
| 2026-11-26 | **D30** `AuditEntries` is append-only: interceptor guard + SQL trigger rejecting `UPDATE`/`DELETE` | screen 78 promises it can't be edited | code guard only |
| 2026-11-26 | **D31** Document numbers are gapless: one `DocumentSequences` row per type, incremented with `UPDATE … OUTPUT` inside the document's own transaction (rollback gives the number back) | auditors see no missing numbers; low concurrency | SQL `SEQUENCE` (no waiting, gaps on failure) |
| 2026-11-26 | **D32** One running counter per type, no yearly reset (`INV-1038`) | matches the UI | yearly `INV-2026-0001` |
| 2026-11-26 | **D33** `rowversion` now on `Stock`, `SalesInvoices`, `PurchaseInvoice`; wallets get it with their new tables (M5/M11) | protects stock today without touching services | also the old balance columns; none now |
| 2026-11-26 | **D34** Numbering starts at 1 with at least 4 digits (`INV-0001`), grows past 9999 | no paper numbers to continue | start numbers from the old books |
| 2026-11-27 | **D35** Old services that write journal entries (sales, purchases, payroll, loans) stay as they are; each module moves them to `IJournalPostingService`; `EntryNumber`/`SourceType` stay nullable until the last one moves (M3 makes them required) | those services are rewritten in M6/M7/M9 anyway | move all of them now |
| 2026-11-27 | **D36** Posted journal entries and their lines are never modified or deleted: guard in `SaveChanges` (`PostedJournalGuardInterceptor`); old purchase-invoice delete with a posted entry now fails (500) until M6 | protects the ledger from every code path | engine-only checks; + DB trigger |
| 2026-11-27 | **D37** A reversal entry is dated on the day of the reversal (caller passes it) | closed months don't change | same date as the original |
| 2026-11-27 | **D38** Engine tests: pure unit tests for the rules + a throwaway-DB harness for the SQL parts; an integration test project comes with CI | no new packages now | integration project now |
| 2026-11-27 | **D39** The approvals card (title, details, why approve is blocked) is built by the type's `IApprovalHandler` when the list is read, one batch per type | balances on the card are always current | snapshot text at submit time |
| 2026-11-27 | **D40** Nobody decides their own approval request (403 `Approval.OwnRequest`), except `super_admin` | separation of duties; the owner can still act | allow everyone |
| 2026-11-27 | **D41** Bulk approve: each request in its own transaction, the reply lists each result | one blocked request doesn't stop the rest | all or nothing |
| 2026-11-27 | **D42** F7-S1 builds the engine only (tested with a throwaway handler); every real request type comes with its module (M1, M5, M6, M7, M9, M11) | no work done twice | move purchase `DeleteStatus` now |
| 2026-11-27 | **D5** Live notifications with SignalR from the start: one hub `/hubs/notifications`, JWT read from `access_token` on that path only | M13 messages need it anyway | polling every 30 s |
| 2026-11-27 | **D43** The push carries only `{ id, unreadCount }`; the client reads the notification with `GET /api/notifications/{id}` (text in the request's language, `canAct` computed then) | one place renders text | full translated item in the push |
| 2026-11-27 | **D44** A type the user turned off is not created at all; approval requests can't be turned off | matches screen 7 «جوه السيستم / لأ» | saved without push/badge |
| 2026-12-01 | **D7** New code uses ClosedXML only; EPPlus and ExcelDataReader are removed in M9 with payroll export / attendance import | one library, no paid license | move payroll export now |
| 2026-12-01 | **D8** `IFileStorage` with a local-disk implementation now; Azure Blob implementation in the deploy session | no untested Azure code | both now |
| 2026-12-01 | **D45** Export limit 5000 rows (more → 400 «narrow the filters»); background export comes with F14 (D6) before M13 | session stays small | in-memory queue now |
| 2026-12-01 | **D46** QuestPDF Community license (company revenue < $1M) | free | Professional; PdfSharp |
| 2026-12-01 | **D47** Frontend lives in `Frontend/sadat-erp/` at the repo root (same branch/PRs as the backend) | clear path, no spaces/brackets | inside `New folder (5)`; separate repo |
| 2026-12-01 | **D48** Translations with Angular's built-in i18n (`@angular/localize`): one build per language (`ar` source, `en` translation), switching language reloads into the other build — screen 3's «من غير reload» no longer holds | Belal's choice: fastest at runtime, official tooling | own typed signal service; Transloco |
| 2026-12-01 | **D49** Own components on the tokens + Angular CDK (overlay, focus trap, bidi, virtual scroll); no Material/PrimeNG | the design is custom (espresso + gold) | Angular Material; PrimeNG |
| 2026-12-02 | **D50** Tokens: access token in memory only; refresh token in `localStorage` when «افتكرني» is ticked, otherwise `sessionStorage` — **now**. **In M1 switch to (b):** refresh token in an HttpOnly `Secure` `SameSite` cookie set by the API (refresh/logout read it; CORS with credentials; the frontend stops storing it) | no backend change before M1; M1 rewrites auth anyway | (b) cookie now; both tokens in storage |
| 2026-12-02 | **D51** Sidebar items carry an optional `permission`; empty = shown to everyone until the module adds its code (the API still enforces) | don't invent permission codes before each module (rule 4) | hide items without a code; invent codes now |
| 2026-12-02 | **D52** The real login screen (screen 1) is built now on the current `POST /api/auth/login`; small changes in M1 | the shell needs a real session to test against | temporary dev login |
| 2026-12-02 | **D53** Drawers and modals open from a service on CDK `Dialog` (`DrawerService`, `ModalService`, `ConfirmService`); each drawer/modal is its own component that gets data and returns a result | Belal's choice: one form can be opened from several screens | template component on CDK Overlay; CSS only |
| 2026-12-02 | **D54** `ToastService` + `sr-toast` in FE-S3, one host in the shell | screen 14 shows it with the four states | with the first module (M1) |
| 2026-12-02 | **D55** `sr-field` takes `error` as text from the screen, no forms library inside; the forms approach is chosen with the first real form (M1 Users) | no forms decision without a real form | bind to Reactive Forms now |
| 2026-12-02 | **D56** `seg`, `tabs`, `switch` are built in FE-S3 | used in 13 / 5 / 2 screens | with the first screen that needs them |
| 2026-12-02 | **D57** `sr-table` takes column definitions (key, header, kind text/number/money/date) + `srCell` templates for special cells; odd tables (stock matrix, permissions grid) use the same table CSS by hand | one place for alignment/formatting; the same column list feeds the export dialog | every screen writes its own `<table>` |
| 2026-12-02 | **D58** A list's filters, page and page size live in the URL query (`ListQuery`) | refresh / back / shared link keep the same result | in memory only |
| 2026-12-02 | **D59** Export dialog: Excel or PDF; current page / all with these filters / selected rows; choose columns; no PNG; more than 5000 rows → export disabled with the reason until F14. Module export endpoints take `format`, the filters, `columns`, and `ids` or `page`/`pageSize` | what users need; PNG needs a new renderer | exactly the mockup with PNG; all-with-filters only |
| 2026-12-02 | **D60** The import review screen and the backend import engine are both built in FE-S4 | Belal's choice: modules find it ready | engine with the first importing module |
| 2026-12-02 | **D61** Import keeps nothing between review and «ضيف السليمين»: the browser sends the same file again and the server reads and checks it again | no table, no migration, no cleanup; the add sees the latest data | `ImportBatches` table + stored file |
| 2026-12-02 | **D62** The valid rows are added in one transaction (all or none); rows invalid at confirm come back as skipped | no half-imported file; matches rule 6 | row by row with per-row results |
| 2026-12-04 | **D63** Roles removed entirely in M1, no temporary policies; old `[Authorize(Roles=…)]` endpoints are super_admin-only until their module rewrites them; `Admin` → `IsSuperAdmin` | Belal's choice: no codes invented before modules, no double work | keep roles as a legacy gate until each module; temporary `Legacy.*` policies |
| 2026-12-04 | **D64** M1 codes under a new `Admin` module (12 codes: Users, UserPermissions, PermissionCategories, PermissionRequests, PasswordResets); `HR.Employees.AssignPermissions`/`RevokeSessions` deleted | matches the screens (الإدارة); no live data yet | keep them under HR |
| 2026-12-04 | **D65** Nobody edits their own permissions/category except super_admin; nobody grants, or edits a category holding, a permission they don't hold | blocks self-escalation | own-account rule only; super_admin only |
| 2026-12-04 | **D66** Temporary password only from `POST /api/users/{id}/temporary-password`, shown once, closes the pending `PasswordReset` request in the same transaction; no approve button on its card | the secret leaves from one place; bulk approve can't return passwords | approve in the center returns it |
| 2026-12-04 | **D67** «+ New user» chooses the type and goes to that module's form (disabled with the reason until it exists); no create endpoint in M1 | employees/customers need their module's data | minimal account from Users; hide the button |
| 2026-12-04 | **D68** Redis optional: no `ConnectionStrings:redis` → `HybridCache` memory-only; Azure uses Redis | nothing to install in dev | Redis required everywhere |
| 2026-12-04 | **D69** M1-S2 does the categories tables (+7 seed categories) and removes roles entirely (DB + code), as contract §1.7 says; M1-S4 no longer does it | Belal's choice: no gap between the contract and the code | (a) categories in S2, roles out in S4; (b) tracker order (categories S3, roles S4) |
| 2026-12-04 | **D70** The 4 old endpoints on the deleted `HR.Employees.AssignPermissions`/`RevokeSessions` codes use `Admin.UserPermissions.View`/`Update` and `Admin.Users.Delete` until the contract endpoints replace them | same meaning as the contract | super_admin-only meanwhile |
| 2026-12-04 | **D71** The permission catalog (modules, screens, permissions) is fixed system-wide: no screen adds or deletes them, only per-user removal/grant. So no DB cascade on the catalog chain; the one-time delete of the 2 old HR codes is explicit SQL | Belal: «ثابتة على مستوى النظام» | whole chain cascades; only Permission→Screen cascades |
| 2026-12-04 | **D72** Role fields leave the employee/representative DTOs; a new employee/representative/customer gets the seed category of their type; the category is changed from the Users screen | no temporary picker before M9/M11 | `permissionCategoryId` in the forms now |
| 2026-12-04 | **D73** `AuthResponse` gets `isSuperAdmin`, loses `role`; frontend `auth.models.ts` reads it | no fake role after roles are gone | temporary `role = "Admin"` until M1-S4 |
| 2026-12-04 | **D74** M1-S3 = everything about permissions (overrides, cache, token, login §2.1, catalog, categories, user permissions, permission requests); M1-S4 = the account (users list, suspend, forgot/temporary password, `/me`, preferences, badges) | one topic per session | tracker wording (S4 much bigger) |
| 2026-12-04 | **D75** M1-S3 also adapts the frontend `core/auth/` (cookie refresh, `/me/permissions`, new login answer) so login never breaks before M1-S5 | no broken frontend between sessions | frontend waits for M1-S5 |
| 2026-12-04 | **D76** Stamp/suspended check runs in `JwtBearerEvents.OnTokenValidated` for every request with a token (also `[Authorize]` without a code and SignalR) → 401 `Auth.SessionExpired`; the permission handler checks the permission only | no endpoint left uncovered | in the permission handler only (contract wording) |
| 2026-12-04 | **D77** Users deleted by the old employee/representative screens (`IsDeleted`) show in screen 10 as suspended with a fixed reason; «رجّع الحساب» is disabled for them | Belal's choice: every account visible | hide them (404) |
| 2026-12-04 | **D78** The approval card link is `{ kind, id }`; the frontend maps `kind` to its route | the backend doesn't know frontend URLs | ready path string |
| 2026-12-04 | **D79** `forgot-password` answers after a fixed minimum time (~1 s) so timing doesn't reveal the account | simple, no background jobs yet | work in the background (needs F14) |
| 2026-12-04 | **D80** All 7 parts of M1-S4 in one session | one topic, a commit per part | split preferences/badges into M1-S4b |
| 2026-12-04 | **D81** WhatsApp is one sending channel for the whole system, built in its own foundation session before M13 (offers need it too), official Meta API preferred; then screen 11 gets «ابعتها واتساب». M1-S4 keeps D66: the admin sees the temporary password once and sends it himself | no infrastructure before its time; the unofficial `whatsapp-web.js` (Lamsa) risks a ban for hundreds of recipients | (b) Lamsa's `whatsapp-web.js` now; (c) Meta Cloud API now |

## Pending decisions (decide when their module comes)
D6 BackgroundService jobs · D10 tax · D11 wallet+ledger · D12 HR questions · D13 loyalty cash expense account · D14 warranty duration · D15 purchases before sales.

## Refactor status
Detailed per-session status: `Docs/docs/refactor/TRACKER.xlsx` (110 sessions). Change explanations: `Docs/docs/refactor/README.md`.
Order: F0 → F1 → F2+F3 → F4+F5+F6 → F7+F8 → (F9 in M1; F10–F15 wired per module; F16 throughout) → M1 → M2+M3 → M4+M5 → M6 → M7 → M8 → M9+M10 → M11 → M12 → M13+M14.
- [x] Backend review + refactor plan + blocking decisions (claude.ai, 2026-10-21/22)
- [x] **F0 — security & critical fixes** (2026-11-17)
- [x] **F1-S1 — .NET 10 + EF Core 10 upgrade** (2026-11-17)
- [x] **F1-S2 — fresh baseline migration (D0)** (2026-11-25)
- [x] **F2-S1 — unified response (structure)** (2026-11-25)
- F2-S2 cancelled (D26): controllers move with their module
- [x] **F3-S1 — audit + change log** (2026-11-26)
- [x] **F4F5-S1 — document numbering + rowversion** (2026-11-26)
- [x] **F6-S1 — journal posting engine** (2026-11-27)
- [x] **F7-S1 — approvals engine** (2026-11-27)
- [x] **F8-S1 — notifications** (2026-11-27)
- [x] **F10-S1 — shared structures (print base, export, files, NameAr/NameEn)** (2026-12-01)
- [ ] F14-S1 (background jobs, D6) — in the M13 sheet, before M13-S1
- [x] **FE-S1 — new Angular project (`Frontend/sadat-erp`)** (2026-12-02)
- [x] **FE-S2 — the shell (login, sidebar, topbar, routing, interceptors)** (2026-12-02)
- [x] **FE-S3 — basic UI components (`shared/ui/*`)** (2026-12-02)
- [x] **FE-S4 — shared table, export, import review** (2026-12-04)
- [x] **M1-S1 — M1 spec + contract (`Docs/docs/contracts/M1.md`)** (2026-12-04)
- [x] **M1-S2 — permission matrix, categories tables, roles removed** (2026-12-04)
- [x] **M1-S3 — categories + overrides + D3 cache/token + login cookie + permissions endpoints** (2026-12-04)
- [ ] **M1-S4 — users list, suspend, password reset, `/me`, preferences, badges** ← next

## Modules / features status
| Module | Backend | Frontend | Notes |
|---|---|---|---|
| Auth & permissions | M1-S3 done: categories + overrides, `HybridCache` access (D3/D76), login on the `sr_rt` cookie, catalog/categories/user-permissions/permission-requests endpoints; next M1-S4 (account) | login on the refresh cookie + `GET /api/me/permissions` (D75); M1 screens after M1-S4 | D3, D63–D76 |
| Frontend foundation | import engine (`IImportService` + `IImportDefinition<TRow>`, FE-S4) | FE-S1–FE-S4 done: `sr-table`, filters + `ListQuery`, export dialog, import upload/review, `/dev/lists` | modules add their own export/import endpoints; next M1 |
| Everything else | exists, to be refactored per plan | old UI, redesign pending | |

## Current work
- 2026-11-17: the revoke-sessions work below is now committed (`2e6a489`) — the note is kept for history.
- As of 2026-10-21 (uncommitted on `fix/backend`, **verify with `git status`**): admin "revoke all sessions" —
  `AuthController.RevokeSessions` (`POST api/auth/revoke-sessions/{targetUserId}`, policy
  `HR.Employees.RevokeSessions`), `IUserSessionService.AdminRevokeSessionsAsync`,
  `UserSessionService` (ExecuteUpdate revoke + audit log + security-stamp bump in one transaction),
  new permission in `EmployeePermissions`, localization key `Permission.SessionsRevoked`,
  `ServiceManager` change. Fits D3 ("logout all devices" bumps the stamp). Finish or park it before F0 (see F0 step 0).

## Known issues & tech debt
- **Access cache (M1-S3, D3):** `HybridCache` L1 is per process: with several API instances and no Redis, another instance may serve a stale `perm:{userId}` until the 5-minute TTL (one instance today; Redis in prod). A change made with raw SQL (not through EF `SaveChanges`) is not evicted either: wait 5 minutes or change the user's `SecurityStamp` too. Category-cell changes are evicted by `PermissionCategoryService` itself (the interceptor doesn't watch `CategoryPermissions`).
- Uncommitted revoke-sessions diff (2026-10-21 review):
  - `Domain/Common/EmployeePermissions.cs`: `namespace Domain.Common;` was replaced by `using Domain.Common;` → class in global namespace; XML doc removed.
  - `ServiceManager.cs`: `_UserSessionService` news up its own `UserSessionService` while the injected `userSessionService` ctor parameter is unused.
  - `UserSessionService.AdminRevokeSessionsAsync`: `IdentityResult` of `UpdateSecurityStampAsync` ignored.
  - `AuthController.RevokeSessions`: no `CancellationToken`; `RemoteIpAddress` is the proxy IP unless forwarded headers are configured.
- `ExecuteUpdate`/`ExecuteDelete` bypass the audit interceptors (F3-S1): never use them on `[Audited]` entities or on entities with `CreateBy`/`UpdateBy` columns.
- F6-S1 (D35/D36): `PostedJournalGuardInterceptor` blocks modifying/deleting posted entries and their lines, but not **adding** a line to a posted entry (old writers save the header, then the lines) — close it in M3. Old `DeletePurchaseInvoice` on an invoice with a posted entry now fails with 500 instead of deleting the ledger (C10) until M6. Old writers still use code strings / `Random` refs and leave `EntryNumber`/`SourceType` null until M6/M7/M9 move them to `IJournalPostingService`; `ExecuteUpdate` on journal tables bypasses the guard. Screen testing of posting/reversal deferred to M3 (manual-entry screen), Belal's call 2026-11-27.
- F7-S1 (D39–D42): approvals engine has no real request type yet, so the center is empty until M1; per-type permission is read from JWT claims (`ApprovalService.AllowedTypes`) until M1 moves it to the cache (D3); the rejection reason is stored but no notification is sent until F8. The approve race check passes, but which guard catches it (status check or `RowVersion`) depends on timing.
- F8-S1: no module sends notifications yet except approvals (F7); others come with their modules. One API instance only: a second one needs a SignalR backplane (Azure SignalR Service or Redis). Old notifications are never deleted until F14. Frontend: SignalR client with `withCredentials: false` (CORS has no `AllowCredentials`).
- `ProductService.EditProduct`/`FromDto` still copy `deleteBy`/`deleteAt`/`createBy` from the DTO; the interceptor overwrites them (D27) — remove the copies in M4.
- Sales/purchase numbers are still `SO{Id}`/`PO{Id}` and journal references `Random` (`EmployeePayrollService`, `EmployeeLoanService`): switch to `IDocumentNumberService` when M6/M7/F6 rewrite them; add a unique index on `InvoiceNumber` then. Decide there whether drafts get their number at save (UI) or at confirm (PLAN).
- `ProfileService` returns hardcoded Arabic messages — `ProfileController` doesn't use `HandleResult`; switch both together in M1 (D26).
- `PayrollDeductionService.cs` lines 84/96: CS8619 nullability warnings.
- Build has ~108 warnings (mostly nullability) — not blocking; to be cleaned per module.
- Swashbuckle stays 9.0.6 (Microsoft.OpenApi 1.x); moving to 10.x needs the Swagger setup in `Program.cs` rewritten for Microsoft.OpenApi 2.
- Tests use xunit v2 (2.9.3), which is deprecated (security fixes only) → move to `xunit.v3` later.
- `Application/Helper/BaseInvoicePdfDocument.cs` / `PurchaseInvoicePdfDocument.cs` use `System.Drawing` (Windows-only, CA1416 ×72 warnings) → break on Azure Linux; M6/M7 move them to `PrintDocumentBase` (F10-S1) and drop `System.Drawing.Common`.
- F10-S1: `AlSadat-Seram.Api/company.json` has empty registration/tax/address/phones (fill real data, or M2 `CompanyProfile`). `appsettings.json` is git-ignored — tracked config goes in tracked files. File bytes are saved before the DB row: a rollback of the caller's transaction after `AttachmentService.AddAsync` leaves an orphan file (cleanup job in F14). Old Excel exports (6 services) and EPPlus/ExcelDataReader stay until their modules (D7). Exports above 5000 rows return 400 until F14-S1.
- Model warnings seen while generating the baseline (left as-is per 3-أ, fix in each module): 25 decimal properties without a precision → default `decimal(18,2)` (`Representatives.OvertimeRatePerHour` vs `decimal(18,4)` in `Employee`); shadow FKs `Previews.ApplicationUserId1/2`; `Payroll`↔`EmployeeLoanPayments` and `Previews`↔`WarrantCertificates` split into two relationships each.
- `ex.Message` reaches the client from 73 places in 12 services (+7 per-row messages): remove it in each module when its service is rewritten (D24).
- Rate limiter (`Program.cs`) counts per `RemoteIpAddress`, 100/min: behind an Azure proxy all users may share one IP → needs forwarded headers / per-user partition before deployment.
- `UnitOfWork.LogError` writes `Logs/errors.log` into a zip with a hardcoded password → replace with `ILogger`.
- DataAnnotations messages in DTOs are still English literals (e.g. `LoginDto`): move them to localization keys in each module (`ApiErrorWriter` already resolves keys).
- `SupplierService` has its own page-size limit (50): align with D23 in M5 (D26).
- D20 (auto-migrate everywhere): in prod the API's DB user needs DDL rights — revisit when the Azure pipeline is set up (alternative: migration bundle in the pipeline).
- 18 endpoints use `Roles="HROrAccountant"` and some `PayrollManager` — roles that don't exist, so nobody (not even Admin) can call them (`PayrollController`, `CollectionRepresentiveRateController`, `CoponCollectionRepresentiveRateController`). Since M1-S2 (roles removed) they are super_admin-only like every old `[Authorize(Roles=…)]` endpoint; fixed for real in M9/M11.
- `AuthenticationService.LogoutAllAsync` doesn't change the security stamp (D3 says it must) and `LogoutAsync` revokes any refresh token it's given without checking it belongs to the caller — fix in M1-S3.
- Full list of critical issues C1–C16 and where each is fixed: `Docs/docs/refactor/PLAN.md` ("مشاكل حرجة").
- `Infrastructure/Services/GoogleAuthServices/GoogleAuthService.cs` still exists although Google login was removed — verify and delete (F0).

- FE-S4: no real export/import endpoint exists yet — each module adds its own (`format`/filters/`columns`/`ids`, and `import/preview`, `import`, `import/errors`, `import/template` on `IImportService`) and wires the frontend then. Import error args format numbers with Latin digits («صف 12»). `/dev/lists` row action buttons are display-only on purpose. The «الفترة» filter comes with the first screen that has dates.
- FE-S3: light-theme values of the new tokens (buttons, notes, inputs, switch, drawer/modal, toast) are derived — the mockups have no light version of them. `/dev/components` samples are not translated (data). `Button` puts its reason next to itself through its `ViewContainerRef`, so it must sit where a sibling `<span>` is fine (inside a flex row). The forms approach (Reactive vs Signal Forms) is still open until M1 (D55). The Topbar keeps its own `.seg` styles (could move to `.sr-toggle-group`).
- FE-S1: D48 (one build per language) means switching language reloads, contrary to screen 3's text; in development each language runs on its own server, so the switch button only works between `/ar/` and `/en/` in a production build. Three light-theme colours (confirmed/cancelled chip fills, faint text) were derived, not taken from the mockup. The dev page chunk is emitted in production but unreachable (route only in dev mode).

## Session log
- 2026-10-21 — Created this file; read repo layout, `Docs/` handoff, and the uncommitted revoke-sessions diff; solution builds with 0 errors.
- 2026-10-21/22 (claude.ai) — Full backend review vs new UI; refactor plan; decisions D0–D4, D9, hosting.
- 2026-10-24 (claude.ai) — Claude Code kit placed: root `CLAUDE.md`, `.claude/commands/{start,handoff}.md`, `Docs/docs/{refactor,ui,requirements}`; merged the two context files into this one.
- 2026-11-16 (claude.ai) — Work mode confirmed: one account at a time (no parallel work). Added to CLAUDE.md: checkpoint after every small part, explain business + changes before any part, impact analysis for every decision. Rough estimate: ~100–140 sessions total.
- 2026-11-17 (claude.ai) — F0 done: revoke-sessions, C1, C2, C3, C15, C16, Google removed. Build 0 errors, 15/15 tests on Belal's PC.
- 2026-11-17 (claude.ai) — F1-S1 done: AutoMapper removed (D19), net10.0, Microsoft packages 10.0.15, unused packages removed, `System.Security.Cryptography.Xml` pinned (NU1903 via EPPlus). Build 0 errors, 15/15 on Belal's PC.
- 2026-11-16 (claude.ai) — Docs, CLAUDE.md, PROJECT_CONTEXT.md, .claude/commands pushed to `fix/backend`; added TRACKER.xlsx (110 sessions) + refactor README (change log). New workflow: Claude implements + pushes, Belal pulls + builds/tests (cloud can't reach nuget.org).
- 2026-11-25 (claude.ai) — Moved the main way of working to Claude Code on Belal's PC: `tools/tracker.py` (tracker updates keeping formulas/validation), `.claude/settings.json` (allowed build/test/git commands, no force-push), `/start` + `/handoff` rewritten, CLAUDE.md "Who does what" has both modes. F1-S2 unchanged: still waiting for `make-baseline.ps1`.
- 2026-11-25 (Claude Code) — F1-S2 done: `InitialCreate` baseline, D20 auto-migrate, D21 no database cascades (`AppDbContext.cs`, `ApplicationBuilderExtensions.cs`, `Program.cs`, `Infrastructure/Migrations`); old Angular app removed; replies on `claude-reply/index.html`. First startup test hit the old DB (rolled back, nothing changed). Build 0 errors, 15/15, confirmed by Belal. Next: F2-S1.
- 2026-11-25 (Claude Code) — F2-S1 done and confirmed: `code`/`traceId`, `ApiErrorWriter`, `PagedResult`, D22–D25; F2-S2 cancelled (D26) and its row removed with `tracker.py remove`. Next: F3-S1.
- 2026-11-26 (Claude Code) — F3-S1 done and confirmed: D27–D30; `AuditFieldsInterceptor` (who/when from the token, UTC), `AuditEntries` + migration `AddAuditEntries` + append-only trigger, `AuditEntriesInterceptor` + `[Audited]` on `Products`/`Supplier` + `IAuditTrail`, `ChangeLogService`/`IAuditableEntity` deleted (`Infrastructure/Data/Interceptors/*`, `Domain/Entities/Audit`, `Domain/Common`, `Program.cs`, `ServiceManager`). 37 checks on a throwaway DB; build 0 errors, 42/42. Left for modules: screen-78 endpoint (M2), marking other entities, field-name translations. Next: F4F5-S1.
- 2026-11-26 (Claude Code) — F4F5-S1 done and confirmed: D31–D34; `DocumentSequences` + `IDocumentNumberService` (`Domain/Enums/DocumentType.cs`, `Domain/Entities/Numbering`, `Infrastructure/Services/NumberingServices`, migration `AddDocumentSequences`), `RowVersion` on `Stock`/`SalesInvoices`/`PurchaseInvoice` (migration `AddRowVersions`) + 409 `Common.ConcurrencyConflict` (`ErrorCodes`, `LocalizationResources`, `ExceptionHandlingMiddleware`). 12 checks on a throwaway DB; build 0 errors, 42/42. Left: `SO{Id}`/`PO{Id}`/`Random` replaced in M6/M7/F6. Next: F6-S1.
- 2026-11-27 (Claude Code) — F6-S1 done and confirmed: D35–D38; `JournalSourceType`, journal entry number/source/reversal link/line note + `IAuditedEntity`/`[Audited(Accounting)]` (migration `AddJournalPosting`), `JournalDraft` + `JournalDraftRules` (11 tests), `IJournalPostingService`/`JournalPostingService` (`PostAsync`/`ReverseAsync`, `JournalErrorCodes`, `Journal.*` keys), `PostedJournalGuardInterceptor` (`Program.cs`). 32 checks on a throwaway DB; build 0 errors, 53/53. `tools/tracker.py --commit` now splits commas and dedupes. Left: engine has no caller yet (M3 manual entry, M6/M7/M9 move old writers), guard misses added lines (M3), screen testing in M3. Next: F7-S1.
- 2026-11-27 (Claude Code) — F7-S1 done and confirmed: D39–D42; `ApprovalRequests` (`Domain/Enums/ApprovalType.cs`, `Domain/Entities/Approvals/ApprovalRequest.cs`, migration `AddApprovalRequests`), `IApprovalHandler`/`IApprovalService` + `ApprovalDtos` + `ApprovalRules` (11 tests), `ApprovalService` (claim → handler → one transaction, 409s, bulk per item), `ApprovalErrorCodes` + `Approval.*` keys, `ApprovalsController`. 40 checks on a throwaway DB; Release build 0 errors, 64/64. Left: real types per module (M1 first), reject notification in F8, permission check moves to the cache in M1. Next: F8-S1.
- 2026-11-27 (Claude Code) — F8-S1 done and confirmed: D5, D43, D44; `Notification` rebuilt + `NotificationMute` (`Domain/Enums/NotificationType.cs`, `Domain/Entities/Notifications`, migration `RebuildNotifications`), old empty notification service/dispatcher/DTO deleted, `INotificationPublisher` + after-commit `NotificationPushInterceptor`/queue/worker, `NotificationService` + `NotificationsController`, `NotificationsHub` `/hubs/notifications` (JWT `access_token` there only), approvals notify deciders/requester; also fixed the global rate limiter on requests without an IP (`Program.cs`). 33 in-process + 14 end-to-end (real host + SignalR client) checks, F7's 40 re-run; Release build 0 errors, 75/75. Note: `3aa68e6` was pushed with deletions only (broken build) and completed by `f979d85`. Left: modules send their own types; backplane if scaled out; cleanup job in F14. Next: F10-S1.
- 2026-12-01 (Claude Code) — F10-S1 done and confirmed: D7, D8, D45, D46 + IBM Plex Sans Arabic TTF; print base (`Infrastructure/Printing/`: `PrintDocumentBase`, `PrintContext`, `PrintContextFactory`, `DocumentPrinter`, `PrintFonts`, `CompanyClock`, `LogoImage`), `ArabicAmountInWords`/`ArabicDigits`, `PrintLog` + `PrintLogService` (migration `AddPrintLogs`), `ConfigCompanyProfileProvider` + tracked `company.json`; `IExportService` (`ExcelExportWriter`, `ExportPdfDocument`) + `FileDownload` + `BaseApiController.HandleFile`; `IFileStorage`/`LocalFileStorage` + `Attachment` + `AttachmentService` + `FileRules` (migration `AddAttachments`); `ILocalizedName` + `LocalizedNames`; `tools/tracker.py add` + F14-S1 row. 30 end-to-end checks on a throwaway DB; build 0 errors, 139/139. Left: endpoints per module, background export (F14-S1), old PDFs in M6/M7. Next: FE-S1.
- 2026-12-02 (Claude Code) — FE-S1 done and confirmed: D47 (a) `Frontend/sadat-erp/`, D48 (c) `@angular/localize` one build per language, D49 (a) own components + CDK; Angular 22.3 workspace (zoneless, OnPush, prefix `sr`, ESLint), `src/styles/_tokens.scss` (dark + light) + `_base.scss` + @fontsource fonts, `core/theme/ThemeService`, `core/i18n/LanguageService`, `core/storage/PreferenceStore`, `shared/pipes/format.pipes.ts`, dev page `/dev/tokens`, 27 texts translated; also Belal's `company.json` data (`16789b9`). Build ar+en, 18/18, lint clean, headless-Chrome screenshots in 5 states. Left: shell (FE-S2), components (FE-S3), table/export/import (FE-S4). Next: FE-S2.
- 2026-12-02 (Claude Code) — FE-S2 done and confirmed: D50 (a now, b in M1), D51 (a), D52 (a); `core/api/` (`ApiClient`, `ApiError`, `apiInterceptor`, proxy to 5036), `core/auth/` (`TokenStore`, `AuthService`, shared 401 refresh, guards, `safeReturnUrl`), `features/auth/login-page` (screen 1) + temporary change-password page, `layout/` (nav items 11 groups / 53 items, Sidebar, Topbar counts, drawer), a placeholder route per item, `/forbidden` + 404, `SrTitleStrategy`; commits `ef5a6cf` `f171d2f` `04b61a4` `e576d7f` `4f10d7d` `19d9da9` `ba563f3`. Build ar+en, 49/49, lint clean, tried against the real API. Found: auth messages are literal strings (fix in M1-S3). Next: FE-S3.
- 2026-12-02 (Claude Code) — FE-S3 done and confirmed: D53 (b) drawers/modals from `DrawerService`/`ModalService`/`ConfirmService` on CDK `Dialog`, D54 (a) toast, D55 (a) `sr-field` error as text, D56 (a) seg/tabs/switch; `src/app/shared/ui/` (button, chip, card, kpi, note, field + `srInput`, seg, tabs, switch, dialog parts, confirm, toast, skeleton, state), `src/styles/_controls.scss` + `_dialogs.scss` + new tokens, login/forbidden/404/coming-soon pages on the shared components, `/dev/components`; commits `13b76b6` `7241e71` `7f49e07` `ec02822` `2505b12` `71964a7` `af81496`. Build ar+en without warnings, 76/76, lint clean, headless-Chrome screenshots (ar/en, dark/light, 390px). Next: FE-S4.
- 2026-12-02/04 (Claude Code) — FE-S4 done and confirmed (2026-12-04): D57 (a) column-def `sr-table`, D58 (a) filters/page in the URL (`ListQuery`), D59 (a) export dialog, D60 (b) import engine now, D61 (a) re-send the file, D62 (a) one transaction; frontend `shared/ui/table/`, `shared/ui/filters/`, `shared/list/`, `shared/export/`, `shared/import/`, `sr-stepper`, `/dev/lists`; backend `Application/{DTOs,Common,Services.contract}/Import`, `Infrastructure/Services/ImportServices`, `Result.MessageArgs`, `ILocalizationService.AllTexts`; commits `a20705a` `6df21f9` `fb214e2` `e423eb8` `450cfc3` `4320e59` `5951430` `00ccccc`. Backend 171/171, frontend build ar+en no warnings, 107/107, lint clean. Next: M1-S1.
- 2026-12-04 — M1-S1: decisions D63–D68 (roles go in M1, `Admin.*` codes, no self-escalation, temp password from the user page, new-user via modules, Redis optional); M1 contract written and approved.
- 2026-12-04 — M1-S2: permission matrix (screens × actions) + 12 `Admin` codes, categories tables (7 from the old roles), user columns (type, status, super admin, must-change, category, last login), roles removed from DB and code; D69–D73. Commits `840409f`, `2d5e1d2`.
- 2026-12-04 — M1-S3: `UserPermissionOverrides` (Grant/Revoke) + effective permissions on `HybridCache` `perm:{userId}`; token = sub + jti + stamp, check in `OnTokenValidated` (D76); login §2.1 (`identifier`, HttpOnly `sr_rt` cookie, logout-all); `GET /api/me/permissions`, `/api/permission-catalog`, `/api/permission-categories`, `/api/users/{id}/permissions|history|category`, `/api/permission-requests` + `PermissionRequestHandler`; old `PermissionController` removed; frontend `core/auth/` on the cookie (D75); D74–D76. Commits `a69bbfa` `4c4f95e` `71e8baf` `360aeb9` `947b9d4` `03b00cf` `7bd3d11` `5398a65`. Back 202/202, front 108/108, e2e 149 checks, browser 8/8. Next: M1-S4.
