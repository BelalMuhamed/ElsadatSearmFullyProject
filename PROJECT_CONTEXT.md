# Sadat Searm ERP — Project Context
_Last updated: 2026-12-24 (M6-S6 coded, waiting for Belal's test) · Read this first in any new session · Update it with `/handoff` at the end of every session._

## Checkpoint (overwrite after every small part — see "Checkpoints" in CLAUDE.md)
- **Step:** M6-S6 (invoice details, screen 24 confirm, cancel, receipt slip) — coded and pushed 2026-12-24, waiting for Belal's test in the browser.
- **Done in this step:** (1) backend prices D174 (`1364a93`, 725 tests); (2) frontend (`2cf4475`, 482 tests, lint, ar+en build): details page `/purchases/invoices/:id`, cancel / cancel request, screen 24 `/:id/confirm` with the split, receipt slip `/:id/receipts/:warehouseId`, links from approvals, change log and stock card.
- **In progress / next part:** fix what Belal finds; when he says it is fine, mark M6-S6 «خلص» in the tracker. Then M6-S7 (returns screen 25, returns list, supplier file purchases, preference rows for return notifications 13 and 14): explain and wait for OK first. Next free decision: D175. Not checked by Claude: the live API with a View-only user (needs a login).
- **Demo data on the dev DB (D139):** products `NL-200` (min 20) and `SF-110` (min 10), warehouses مخزن السادات and مخزن القاهرة, opening stock `JE-0002`, transfer `TR-0001`, plus what Belal added while testing.
- **Uncommitted changes:** none, except Belal's `Frontend/sadat-erp/angular.json` (`analytics: false`) — never commit it.
- **Decisions taken in this step:** D174 (a, 2026-12-24): purchase prices need `Purchases.Invoices.ViewPrices`, or any create/update/confirm/approve code of invoices or returns.
- **Gotcha:** run the frontend test suite alone: next to `dotnet test` its specs hit the 5 s timeout and dozens fail. An API on 5036 locks the Debug `bin`: build/test with `--artifacts-path <scratchpad>/artifacts`; `dotnet test` on the `.slnx` does not build `AlSadat-Seram.Api`, so run `dotnet build` too. Migrations with `--configuration Release`. `dotnet run` without a launch profile is Production → old DB; use `--launch-profile http`. Frontend: `npx ng serve --port 4400 --host 127.0.0.1`. Dev DB = `SadatSearmErp` on `.\SQLEXPRESS` (Windows login; `sqlcmd -I` for writes, filtered indexes). `Category.*` message keys belong to permission categories — product categories use `ProductCategory.*`. A DB check without a harness: a temporary xunit test on the dev DB inside a rolled-back transaction (fake `ICurrentUserService`/`ILocalizationService`), deleted after. A service that opens its own transaction is checked with real commits on a temporary copy of the dev DB (`BACKUP … COPY_ONLY` + `RESTORE` under another name, dropped after).
- **Open questions:** none.

## Overview
ERP for Sadat Searm (sanitary-ware / plumbing products manufacturer & distributor): sales/purchase invoices, stock & warehouses,
treasury & journal entries, HR (employees, attendance, leaves, loans, payroll, deductions),
sales reps, merchants/distributors, plumbers loyalty (inspection → points → coupons → gifts/cash).
Phase: **backend refactor to serve the new UI** (the new UI in `Docs/` is the source of truth; the old Angular app is dropped).
Plan: `Docs/docs/refactor/PLAN.md` (online original: https://claude.ai/artifact/BbH94DNQysKSDn5vQnkR6w).

## Stack
- Backend: .NET 10 (`net10.0`, nullable on — since F1-S1), ASP.NET Core, EF Core 10.0.16 code-first, SQL Server,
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
| 2026-12-10 | **D82** The Topbar's (and login's) theme/language buttons save to the account at once when signed in | the account's preferences win, so a device-only choice would bounce back after the reload | device-only until sign-out |
| 2026-12-10 | **D83** Until the user saves preferences for the first time, the device's choice stays (`GET /api/me/preferences` returns `isSaved`); the first save stores all current choices | a new user who picked English on the login page isn't flipped to Arabic | the defaults win |
| 2026-12-10 | **D84** Forms in the whole app use Angular **Signal Forms** (`@angular/forms/signals`, stable in 22) — settles D55 | fits signals/zoneless, least code | Reactive Forms; by hand |
| 2026-12-10 | **D85** Changing my username or phone (`PUT /api/me`) needs the current password | an open session could move the phone, then «forgot password» sends the temporary password to the attacker | a confirm only |
| 2026-12-10 | **D86** The API's 100 requests/minute count per signed-in user, per IP only for anonymous requests (coded in M1-S6, `9169cb9`) | a whole office shares one IP, so it shared one bucket | raise the number; leave until the deploy |
| 2026-12-10 | **D87** A new password equal to the current one (so the temporary one) is refused (coded in M1-S6, `9169cb9`) | the admin who sent the temporary password would keep knowing it | allow it |
| 2026-12-10 | **D88** Changing a user's category saves by itself after a confirm, apart from the permission cells | a big change deserves its own confirm; no new endpoint | saved with the cells in one button |
| 2026-12-10 | **D89** `GET /api/permission-categories` (the list) is readable with `Admin.Users.View` too | the users list's category filter; the names already show next to each user | hide the filter without the categories permission |
| 2026-12-10 | **D90** The frontend reads the permissions again before the forbidden page; SignalR updates come with M13 | a just-approved request opens the page at once | SignalR now; wait up to 15 min |
| 2026-12-11 | **D91** Saving a category deletes its users' exceptions that became pointless | what the screen shows is what the user has; same as changing a user's category | keep the hidden rows and not count them |
| 2026-12-11 | **D92** A category is renamed / deleted from a «⋯» menu on its card (screen 12) | everything in one screen, like the users list | a full edit page |
| 2026-12-11 | **D93** A category has an optional English name | the English version has no Arabic names; the column exists | Arabic only |
| 2026-12-11 | **D94** A forgotten-password request makes the temporary password from its own row | the user's page needs another permission | a link to the user's page (D66) |
| 2026-12-11 | **D95** The approvals center lists answered requests too (`view=Decided`) | the design has it; who approved what in one place | pending only |
| 2026-12-11 | **D96** Sensitive permissions may be in a bulk approve, and the confirm names them | Belal's choice: fewer clicks | one by one |
| 2026-12-11 | **D97** One permission per M2 screen: Regions (instead of Governorates + Cities), CompanyProfile ▲, leave types & holidays, ChangeLog ▲ under «الإدارة»; Departments under HR. Holders of the 6 old codes get Regions by migration | the matrix matches the sidebar | keep the old codes and add the missing ones |
| 2026-12-11 | **D98** A public holiday is one row with from/to dates | an Eid is edited once | a row per day |
| 2026-12-11 | **D99** The change-log permission (sensitive) shows the whole log | full review; easy to narrow later | only the screens the user can open |
| 2026-12-11 | **D100** Departments get a small page under HR (not in the design) | ready before M9's employees | wait for M9 |
| 2026-12-11 | **D101** Seed the 27 governorates + main cities (with Sadat City) in both languages; the rest by import | usable from day one | translate the existing 22; every city in Egypt |
| 2026-12-11 | **D102** M2 contract review: HR category gets Departments + leaves/holidays automatically; `TaxCard` stays `14`; 4 leave types seeded; past holidays editable until M9; regions import adds cities only | Belal's choices (1a 2b 3a 4a 5a) | — |
| 2026-12-12 | **D103** The regions import ships with the regions screen (M2-S3) | the «استيراد ▾» button is on that screen; test it once | keep it for M2-S4 |
| 2026-12-12 | **D104** Own `sr-date` day picker (CDK calendar, week from Saturday, `yyyy-MM-dd`) | dates look the same on any device language | the browser's `input type=date` |
| 2026-12-12 | **D105** A list's date filter = two `sr-date` fields «من»/«لحد» in the filter bar (`sr-filter-dates`), `from`/`to` in the URL | Belal's choice: simple and explicit | preset chip «آخر ٧ أيام ✕» with a menu |
| 2026-12-12 | **D106** A change-log line with several fields shows the first two + «و N كمان» | table stays readable | all stacked; one + side drawer |
| 2026-12-12 | **D107** Departments are added and edited inline in their row | same as leave types; only two names | small modal |
| 2026-12-12 | **D10** Tax: one VAT rate in `CompanyProfile` (starts at 14%) is the invoice's starting value and can be changed on the invoice; separate purchase-tax and sales-tax system accounts | covers tax-exempt customers | rate fixed from the company; rate per product |
| 2026-12-12 | **D108** Journal entries list and account statement are built on our list pattern (not in the design) | drafts need a place to be found and posted | statement only |
| 2026-12-12 | **D109** Accounting permissions: `Accounting.Accounts` (View, Create, Update, Export), `Accounting.JournalEntries` (View, Create, Post, Reverse▲, Export) | separation between writing and posting | one `Accounting.Manage` |
| 2026-12-12 | **D110** A posted manual entry is reversed directly by a `Reverse`▲ holder with a reason, no approval request; document entries are reversed from their document | rare action, permission already sensitive | approval request |
| 2026-12-12 | **D111** M3 contract review: no account delete (rename/deactivate only); «محاسب» gets every accounting code except Reverse▲; `JE-` number at posting only; no manual sub-accounts under customers/suppliers/rep custody; deactivate needs zero balance and no active children; statement and journal list open on the current month; VAT rate field on screen 75; expenses parents `5.3`/`5.4`; payroll/loan codes stay until M9 (C9) | Belal approved all 9 points (a) | delete unused accounts; number drafts on save |
| 2026-12-12 | **D112** (M3-S3) The posted-entry guard also blocks adding a line to any posted entry, as contract M3 §1.4 says; the old services that save the entry then its lines (sales/purchase invoice, sales return, loans, payroll) fail until their modules move to the engine (c). | Belal: the old screens aren't needed; full protection now | a) only numbered entries; b) postpone to M9 |
| 2026-12-12 | **D113** (M3-S3) Migration `M3JournalEntries` deletes every old entry without a `JE-` number (and its lines, and the invoice links to it); the new code has no legacy-entry handling (a). | No live data (D0); old screens not needed | b) keep them with no special handling |
| 2026-12-13 | **D114** (M3-S4) «عرض الحركة» stays hidden on screen 39 until M3-S5 adds the statement page and the button together | keeps M3-S4 to the tree; the statement is tested with posted entries in M3-S5 | build the statement now; disabled button with a reason |
| 2026-12-13 | **D115** (M3-S4) Deactivate/activate an account from a «⋯» menu in its panel; a blocked item shows its reason | same pattern as categories (D92), regions, departments; panel stays as designed | a visible third button |
| 2026-12-13 | **D116** (M3-S4) `GET /api/accounts/{id}` returns `allowsCashOrBank` (from `AccountRules.KindAllowed`); the add modal asks «عادي / خزنة / بنك» only when true | the rule lives in one place (server) | always show the choice and let the server refuse; frontend checks code `1.1.1` |
| 2026-12-13 | **D117** (M3-S4) «+ حساب فرعي» adds under the account selected in the tree; disabled with a reason when nothing is selected or `canAddChild` is false | as designed; every blocked button says why | a parent picker inside the modal |
| 2026-12-14 | **D118** (M3-S5) Server-search pickers use the shared `sr-combobox`; each customer/supplier/rep keeps its own chart account (no sub-ledger) | built once for accounts, customers, products; matches the design and contract | plain select of every account; accounts-only picker; control account + sub-ledger |
| 2026-12-13 | **D119** (M3-S5) A posted or system entry opens read-only on screen 38 at `/accounts/journal/{id}` | one stable link from the list, statement and change log | drawer over the list |
| 2026-12-13 | **D120** (M3-S5) «عرض الحركة» is its own page `/accounts/statement/{id}` | full-width table, shareable link | drawer over the tree |
| 2026-12-13 | **D121** (M3-S5) The balance card shows the difference only | no misleading guess of the wrong line | guess when one line is on the smaller side |
| 2026-12-15 | **D122** (M3-S5) A picker search matching a parent account lists the accounts under it, the parent as a locked row (`isPostable: false`) | the accountant searches by the group he knows and sees why the parent can't be picked | leave as is; allow posting on parents |
| 2026-12-15 | **D123** (M4-S1) Inventory permission codes: `Inventory.Products/ProductCategories/Warehouses/Stock/Transfers/StockCounts`, cost behind `Stock.ViewCost`, approve and deactivate ▲ | matches the design («الجرد · تأكيد»، «عرض التكلفة») and lets each job get only its part | fewer codes (categories inside products, transfer inside stock) |
| 2026-12-15 | **D124** (M4-S1) Quantities `decimal(18,3)` everywhere, sales/inspection items move off `int` | any unit (metre, kilo) works later without another migration | `int` pieces everywhere |
| 2026-12-15 | **D125** (M4-S1) Opening stock by Excel import per warehouse with unit cost → opening movements + Dr Inventory / Cr Opening balances | cost is right from day one and the books balance | first count as opening; purchase invoices only |
| 2026-12-15 | **D126** (M4-S1) Old purchase/sales services move `Stock` only through `IStockLedger` from M4-S3 | the item card and the balance always agree | leave them until M6/M7 |
| 2026-12-15 | **D127** (M4-S1) A warehouse under a running count accepts no movement; difference = counted − book | no mismatch from sales during the count | movements continue, difference against the start snapshot (the design's text) |
| 2026-12-15 | **D128** (M4-S1) M4 contract review: all 14 points (a) | see contract M4 §4 | the (b) options listed there |
| 2026-12-16 | **D129** (M4-S2) Warehouse deactivate/activate/preview built in M4-S4 with transfers | the deactivation moves stock by a transfer; written once | empty-warehouse-only version now |
| 2026-12-16 | **D130** (M4-S2) Delete the 5 old inventory controllers + 6 services + DTOs in M4-S2 | the renames break them and no screen uses them | patch the 3 stock/transfer ones until M4-S3/S4 |
| 2026-12-18 | **D131** (M4-S2) An import never creates what it refers to: unknown/inactive category in the products import = row error; opening stock refuses an unknown product | categories are added on purpose from their tab, a typo can't make a second «خلاطات» | the import creates a missing category (D128 point 3) |
| 2026-12-18 | **D132** (M4-S3) Opening-stock journal entry `SourceId` = warehouse id | the entry opens the warehouse it came from | allow a null `SourceId` for opening stock |
| 2026-12-18 | **D133** (M4-S3) Product code locks after the first stock movement or the first invoice line (draft too) | printed drafts never show an old code | lock after a movement only |
| 2026-12-18 | **D134** (M4-S4) All six parts stay in one session, commit after each | same plan as the contract | counts in their own session |
| 2026-12-18 | **D135** (M4-S4) Ledger takes a shared lock on the warehouse row, count start/close and deactivation an exclusive one | no movement slips past a starting count | accept the rare race |
| 2026-12-18 | **D136** (M4-S4) One notification per count to `StockCounts.Approve` holders when all lines are counted | a frozen warehouse stops sales, so a late approval is costly | no notification (contract) |
| 2026-12-18 | **D137** (M4-S4) Drop the old transfer tables, create `StockTransfers`/`StockTransferLines` | no data (D0), clean schema | rename tables and columns |
| 2026-12-18 | **D138** (M4-S5) Product images show in the list, shrunk to 800px in the browser before upload; `GET /api/products/{id}/image` is outside the 100/min limit, still signed-in only | as designed, small requests | image on the product file only; signed links |
| 2026-12-18 | **D139** (M4-S5) Claude creates test data (2 warehouses, opening stock, a transfer) through the API on the dev DB | the stock card can be tested before screen 35 exists | build screen 35 now; test in M4-S6 |
| 2026-12-18 | **D140** (M4-S6) Opening stock and deactivate sit in the warehouse card's «⋯» | rare and sensitive; same as products and accounts | a visible red button |
| 2026-12-18 | **D141** (M4-S6) The stock matrix gets a search box | hundreds of products; the API supports it | as the design, filters only |
| 2026-12-18 | **D142** (M4-S6) Claude adds test data for the matrix through the API on the dev DB — not carried out: it needs the seed password, which Belal was not asked about; the screens were tested without it | every colour and hint can be seen | Belal adds it on the screens |
| 2026-12-19 | **D11** (M5-S1, a) Points = a wallet per customer and plumber + an append-only ledger (reason, document, status) | one balance, every point has a line | keep `PointTransactions` |
| 2026-12-19 | **D153** (M5-S1, a) `Customers` table with its own `int` key, linked to the user | same shape as suppliers and plumbers; tables are empty now | the user id stays the key |
| 2026-12-19 | **D154** (M5-S1, a) Opening balances of customers and suppliers by a separate Excel import, one entry against «أرصدة افتتاحية», optional points for customers | hundreds of parties without typing errors | a manual opening entry |
| 2026-12-19 | **D155** (M5-S1, a) Tabs and buttons of modules not built yet stay hidden | nothing on screen that doesn't work (as D114) | show them as «being built» |
| 2026-12-19 | **D156** (M5-S1, a) Permissions `Sales.Customers`, `Purchases.Suppliers`, `Loyalty.Plumbers`; `ViewBalance` for customers and suppliers; Deactivate▲ | a rep can see customers without balances | no `ViewBalance` |
| 2026-12-19 | **D157** (M5-S1, a) Suspending a customer also closes their login; statement and collection keep working | one switch, nothing forgotten | two separate suspensions |
| 2026-12-19 | **D158** (M5-S1) M5 contract review, all 12 points (a) | — | the alternatives are in the contract §4 |
| 2026-12-19 | **D159** (M5-S2) all M5 Excel imports (customers, suppliers, plumbers, opening balances) are built in M5-S3 (b) | M5-S2 is shorter, so the customer screens can start sooner | customers/suppliers imports in M5-S2 |
| 2026-12-22 | **D160** (M5-S4) first passwords on import keep the full-strength hash (b) | stronger if the DB leaks; big files are split | a lighter hash for first passwords |
| 2026-12-22 | **D161** (M5-S5) suppliers imports ship with the suppliers screens (a) | statements are tested with real balances | in M5-S6 with the plumbers |
| 2026-12-22 | **D162** (M5-S6) a new plumber's login is made from their file (a) | nobody gets a login by mistake | also a switch in the add form |
| 2026-12-22 | **D163** (M5-S6) logins for the picked plumbers from the list (b) | imported plumbers come without logins | one by one until the plumber app |
| 2026-12-23 | **D15** (M6-S1) purchases before sales (a) | costs are right before selling, simpler cycle first | sales first |
| 2026-12-23 | **D164** (M6-S1) `PUR-` number at confirmation, drafts really deleted (b); same for `INV-` | gapless numbers, no dead drafts | number at first save, as in the design |
| 2026-12-23 | **D165** (M6-S1) return/cancel cost difference on its own account (a) | the inventory account keeps matching the goods | goods leave at the purchase price |
| 2026-12-23 | **D166** (M6-S1) confirming is sensitive, in no category at first (a) | someone reviews before stock and debt move | give it to the accountant |
| 2026-12-23 | **D167** (M6-S1) M6-S3 split in two (a) | each money/stock part reviewed alone | one big session |
| 2026-12-23 | **D168** (M6-S1) supplier invoice number optional, repeated = warning | not every supplier numbers his papers | required and unique |
| 2026-12-23 | **D169** (M6-S1) one invoice into several warehouses, fully allocated | goods go where they are needed; a short delivery is fixed in the draft | one warehouse per invoice |
| 2026-12-23 | **D170** (M6-S1) contract review points 1, 2, 6 as proposed (a) | entry on the confirmation day, repeated product allowed, keeper slip without prices | see M6.md §4 |
| 2026-12-23 | **D171** (M6-S1) a confirmed purchase return is cancelled through an approval (b) | a wrong return needs a clean undo | no cancel, buy the goods again |
| 2026-12-23 | **D172** (M6-S1) a return takes goods from several warehouses, split suggested (b) | goods may be spread; the screen stays one box per product | one warehouse per return |
| 2026-12-23 | **D173** (M6-S1) the accountant drafts a return, the manager confirms (b) | managers don't have time to type returns | only the confirmer makes it |
| 2026-12-24 | **D174** (M6-S6) purchase prices need a new `Purchases.Invoices.ViewPrices` (a) | a viewer must see a draft's products, not what we pay | only writers see prices; every viewer sees them |

## Pending decisions (decide when their module comes)
D6 BackgroundService jobs · D12 HR questions · D13 loyalty cash expense account · D14 warranty duration · D15 purchases before sales.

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
- [x] **M1-S4 — users list, suspend, password reset, `/me`, preferences, badges** (2026-12-10)
- [x] **M1-S5 — frontend: login, forgot password, my profile & preferences** (2026-12-10)
- [x] **M1-S6 — frontend: users list, user permissions, forbidden page** (2026-12-10)
- [x] **M1-S7 — frontend: permission categories** (2026-12-11)
- [x] **M1-S8 — frontend: approvals center** (2026-12-11) — M1 complete
- [x] **M2-S1 — M2 spec + contract (`Docs/docs/contracts/M2.md`)** (2026-12-11)
- [x] **M2-S2 — the whole M2 backend** (2026-12-12)
- [x] **M2-S3 — frontend: regions, company profile, leave types + holidays** (2026-12-12)
- [x] **M2-S4 — frontend: change log + departments** (2026-12-12) — M2 complete
- [x] **M3-S1 — M3 spec + contract (`Docs/docs/contracts/M3.md`) + D10 (tax)** (2026-12-12)
- [x] **M3-S2 — backend: system accounts + chart of accounts** (2026-12-12) — Swagger test deferred: Belal tests through the M3 screens
- [x] **M3-S3 — backend: journal entries + account statement** (2026-12-13) — endpoints tested later through the M3 screens
- [x] **M3-S4 — frontend: chart of accounts (screen 39) + VAT field (screen 75)** (2026-12-13) — Belal tested in the browser
- [x] **M3-S5 — frontend: journal entry (38), entries list, account statement** (2026-12-15) — Belal tested in the browser; D118–D122
- [x] **M4-S1 — M4 spec + contract (`Docs/docs/contracts/M4.md`)** (2026-12-15) — D123–D128
- [x] **M4-S2 — backend: product categories, products (image, export, import), warehouses, inventory lookups** (2026-12-18) — D129–D131; tested later through the M4 screens
- [x] **M4-S3 — backend: stock movements + `IStockLedger`, opening stock, product card** (2026-12-18) — D132–D133; tested later through the M4 screens
- [x] **M4-S4 — backend: transfers, stock counts, stock matrix, warehouse deactivate** (2026-12-18) — D134–D137; tested later through the M4 screens
- [x] **M4-S5 — frontend: products + categories (screen 31), product file + stock card (screen 32)** (2026-12-18) — D138–D139; Belal tested in the browser
- [x] **M4-S6 — frontend: stock matrix (30) + warehouses (35)** (2026-12-19) — D140–D142; Belal tested in the browser
- [ ] **M4-S7 — frontend: transfer between warehouses (33)** — next

## Modules / features status
| Module | Backend | Frontend | Notes |
|---|---|---|---|
| Auth & permissions | M1-S3 done: categories + overrides, `HybridCache` access (D3/D76), login on the `sr_rt` cookie, catalog/categories/user-permissions/permission-requests endpoints; M1-S4 done: users list, suspend, password reset, `/api/me/*` | login on the refresh cookie + `GET /api/me/permissions` (D75); M1 screens after M1-S4 | D3, D63–D76 |
| Frontend foundation | import engine (`IImportService` + `IImportDefinition<TRow>`, FE-S4) | FE-S1–FE-S4 done: `sr-table`, filters + `ListQuery`, export dialog, import upload/review, `/dev/lists` | modules add their own export/import endpoints; next M1 |
| Accounting (M3) | M3-S2/M3-S3 done: system accounts, `api/accounts` (tree, detail, add, rename, deactivate, export, statement + export + print), `api/journal-entries` (drafts, post, reverse, list, export), lookups (parent search, D122), `vatRate` | M3 done: chart of accounts (39), VAT field on 75, entry (38), entries list, statement, shared `sr-combobox` | D9, D10, D108–D122 |
| Inventory (M4) | M4-S2 to M4-S4 done: `api/stock-transfers`, `api/stock-counts`, `api/stock/matrix`, `api/warehouses/{id}/deactivate`; `StockMovements` + `IStockLedger`, opening stock `api/warehouses/{id}/opening-stock/*`, `api/stock/card` (+print/export); `api/product-categories`, `api/products` (list, details, add/edit, (de)activate, image, export, import), `api/warehouses` (list, add, edit; deactivate in M4-S4), lookups (products/categories/warehouses/keepers) | M4-S5 done: products, categories, product drawer + image, import, product file + stock card; matrix/warehouses M4-S6, transfer M4-S7 | transfers/counts/matrix/deactivate M4-S4 |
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
- M4-S5: a transfer number on the stock card has no link until its screen exists (`documentPages` in `stock-card-table.ts`); «حوّل لمخزن تاني» on the product file waits for M4-S7; the import review screen does not show a row's `note` yet (needed by the stock-count import).
- **Weekly day off in payroll (found in M2-S2, fix in M9):** `Application/Helper/EmployeeWorkingDaysCalculate.cs` maps `WeekDays` (Saturday = 0) to `DayOfWeek` wrongly: a first day off on Saturday never matches, and a second day off counts as the following day. Wrong working days → wrong payroll figures.
- **Access cache (M1-S3, D3):** `HybridCache` L1 is per process: with several API instances and no Redis, another instance may serve a stale `perm:{userId}` until the 5-minute TTL (one instance today; Redis in prod). A change made with raw SQL (not through EF `SaveChanges`) is not evicted either: wait 5 minutes or change the user's `SecurityStamp` too. Category-cell changes are evicted by `PermissionCategoryService` itself (the interceptor doesn't watch `CategoryPermissions`).
- Dev server (`ng serve`) has one language build, so the language button is locked there on purpose («النسخة دي شغالة بلغة واحدة بس.»); it works on the production build (`/ar/` ↔ `/en/`). Test English with `npx ng serve --configuration=en --port 4401` (log in again: storage is per port).
- Belal's other project (Ghana Inventory) may be running on port 4200: run ours with `npx ng serve --port 4300`. The API has Swagger (`http://localhost:5036/swagger`, Development only), not Scalar.
- `ExecuteUpdate`/`ExecuteDelete` bypass the audit interceptors (F3-S1): never use them on `[Audited]` entities or on entities with `CreateBy`/`UpdateBy` columns.
- **Old journal writers fail since M3-S3 (D112):** the guard blocks adding a line to a posted entry, so the old sales/purchase invoice, sales return, loan and payroll services (entry saved, then lines) end in 500 until M6/M7/M9 move them to `IJournalPostingService`.
- F7-S1 (D39–D42): approvals engine has no real request type yet, so the center is empty until M1; per-type permission is read from JWT claims (`ApprovalService.AllowedTypes`) until M1 moves it to the cache (D3); the rejection reason is stored but no notification is sent until F8. The approve race check passes, but which guard catches it (status check or `RowVersion`) depends on timing.
- F8-S1: no module sends notifications yet except approvals (F7); others come with their modules. One API instance only: a second one needs a SignalR backplane (Azure SignalR Service or Redis). Old notifications are never deleted until F14. Frontend: SignalR client with `withCredentials: false` (CORS has no `AllowCredentials`).
- M4-S3: old purchase/sales services now move stock through `IStockLedger` (D126) but still fail at their journal writes (D112) until M6/M7; deleting a received purchase invoice takes the goods out at the current average (no longer removes its own cost from the average). The purchase invoice edit changes items without moving stock (old bug, M6). `Warehouse.Counting` shows an empty count number until M4-S4. Frontend journal list doesn't know source `OpeningStock` (M4-S5).
- M4-S2: the «only one default warehouse» filtered index and the default move (`WarehouseService`) have no DB test (no harness, D38); verified only by code order + `RowVersion` → test on screen 35. A product image delete that fails after a new upload leaves an extra old attachment (never shown; the newest is read).
- Sales/purchase numbers are still `SO{Id}`/`PO{Id}` and journal references `Random` (`EmployeePayrollService`, `EmployeeLoanService`): switch to `IDocumentNumberService` when M6/M7/F6 rewrite them; add a unique index on `InvoiceNumber` then. Decide there whether drafts get their number at save (UI) or at confirm (PLAN).
- `PayrollDeductionService.cs` lines 84/96: CS8619 nullability warnings.
- Build has ~108 warnings (mostly nullability) — not blocking; to be cleaned per module.
- Swashbuckle stays 9.0.6 (Microsoft.OpenApi 1.x); moving to 10.x needs the Swagger setup in `Program.cs` rewritten for Microsoft.OpenApi 2.
- Tests use xunit v2 (2.9.3), which is deprecated (security fixes only) → move to `xunit.v3` later.
- `Application/Helper/BaseInvoicePdfDocument.cs` / `PurchaseInvoicePdfDocument.cs` use `System.Drawing` (Windows-only, CA1416 ×72 warnings) → break on Azure Linux; M6/M7 move them to `PrintDocumentBase` (F10-S1) and drop `System.Drawing.Common`.
- F10-S1: `AlSadat-Seram.Api/company.json` has empty registration/tax/address/phones (fill real data, or M2 `CompanyProfile`). `appsettings.json` is git-ignored — tracked config goes in tracked files. File bytes are saved before the DB row: a rollback of the caller's transaction after `AttachmentService.AddAsync` leaves an orphan file (cleanup job in F14). Old Excel exports (6 services) and EPPlus/ExcelDataReader stay until their modules (D7). Exports above 5000 rows return 400 until F14-S1.
- Model warnings seen while generating the baseline (left as-is per 3-أ, fix in each module): 25 decimal properties without a precision → default `decimal(18,2)` (`Representatives.OvertimeRatePerHour` vs `decimal(18,4)` in `Employee`); shadow FKs `Previews.ApplicationUserId1/2`; `Payroll`↔`EmployeeLoanPayments` and `Previews`↔`WarrantCertificates` split into two relationships each.
- `ex.Message` reaches the client from 73 places in 12 services (+7 per-row messages): remove it in each module when its service is rewritten (D24).
- Rate limiter: per signed-in user since M1-S6 (D86); anonymous requests (login, forgot-password) still count per `RemoteIpAddress` → behind an Azure proxy they need forwarded headers before deployment.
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
- 2026-12-04/10 — M1-S4: `GET /api/users` + export, suspend/reactivate/revoke-sessions, forgot + temporary password (`PasswordResetHandler`), `UserPreferences` (migration `M1UserPreferences`), `/api/me`, `/api/me/password|preferences|badges`; old `ProfileController` removed; D77–D81. Commits `4fec8c0`…`51c44f5`. 215/215. Closed by Belal 2026-12-10. Next: M1-S5.
- 2026-12-10 — M1-S5: the sign-in pages, forgot/change password, profile and preferences, badges in one call; backend `isSaved` + `currentPassword`; browser check in Edge; D82–D87. Commits `efbb907`…`de28993`. Confirmed by Belal 2026-12-10. Next: M1-S6 (D86 + D87 first).
- 2026-12-10 — M1-S6 closed (Belal confirmed): users list, user permissions and forbidden pages; D86–D90; commits `9169cb9` → `a741498`. New rule: hand over running, with test scenarios only.
- 2026-12-11 — M1-S7 closed (Belal confirmed): permission categories (screens 12, 13), saving a category drops its users' pointless exceptions, the 4 categories new accounts start in cannot be deleted; D91–D93; commits `6600ec3` → `ed028a3`. Backend 227/227, frontend 203/203. Next: M1-S8.
- 2026-12-11 — M1-S8 closed (Belal confirmed), so M1 is complete: approvals center (screen 9), answered requests, temporary password from the row, bulk approve; D94–D96; commits `c5a800f` → `c7907a3`. Backend 227/227, frontend 215/215. Next: M2-S1.
- 2026-12-11 — M2-S1 closed (Belal approved the contract): `Docs/docs/contracts/M2.md`; D97–D102; commits `16a1f76` → `118d500`. Next: M2-S2.
- 2026-12-12 — M2-S2 closed (Belal confirmed): regions, company profile (print header from the DB), leave types + holidays (from/to), departments + lookups, change log; C11/C12 closed for departments and holidays; commits `6f5b447` → `7519e55`. Backend 249/249. Next: M2-S3.
- 2026-12-12 — M2-S3 closed (Belal tested and confirmed): frontend screens 76 regions (+ Excel import, D103), 75 company profile (A4/A5 preview), 77 leave types + holidays; own date field `sr-date` (D104); print fix for `+` phone numbers; commits `8b69e58` → `eb3b7e7`. Front 255/255, back 249/249. Next: M2-S4.
- 2026-12-12 — M2-S4 closed (Belal tested and confirmed), so M2 is complete: departments page (D100, inline rows D107), shared `sr-filter-dates` (D105) + `sr-date compact`, change log screen 78 (last 7 days start via `defaultFiltersGuard`, D106, «افتح» by kind + permission, export); commits `c0aa664` → `2ec921b`. Frontend 272/272, backend 249/249. Next: M3-S1.
- 2026-12-12 — M3-S1 closed (Belal approved the contract): `Docs/docs/contracts/M3.md` (tables + 13 new system accounts, journal status/number at posting, VAT `CompanyProfile.VatRate`, `Accounting.*` permissions, endpoints, messages); decisions D10 b, D108–D111; paper only, backend build 0 errors and 249/249 tests unchanged; commits `d0c4f2c` → `d5b23af` + close. Next: M3-S2.
- 2026-12-12 — M3-S2 closed: accounting permissions (`Accounting.*`, Post/Reverse actions); migration `M3Accounts` (rename `AccountName`→`NameAr`, `NameEn`, `CodeSortKey`, `Kind`, party FKs, `CompanyProfile.VatRate`, cash restructure, sort keys, party links backfilled) + system-accounts upsert by `SystemCode` (27); `api/accounts` (tree, detail, create, rename, activate/deactivate, export), `api/lookups/accounts`, party-account methods, `vatRate` on company profile; old `TreeAccountsController` + most of `ITreeAccounts` removed. Build 0 errors, 287/287 tests. Not tested in Swagger: Belal tests through the M3 screens. Next: M3-S3.
- 2026-12-13 — M3-S3 closed: `JournalEntries` `Status`/`PostedAt`/`PostedBy`/`ManualType`/`RowVersion`, `EntryDate` `date`, migration `M3JournalEntries` (old unnumbered entries deleted, D113), guard blocks new lines on posted entries (D112); `api/journal-entries` (list, detail, draft create/update/delete, post via engine `PostDraftAsync`, reverse, export entries/lines) in new `JournalEntryService` + `JournalEntriesController`; statement `GET /api/accounts/{id}/statement` + export + A4 print (`AccountStatementDocument`, SQL window function, C14 closed); old `JournalEntryController`/`JournalEntryService`/`JournalEntryDetailsService` deleted. 305/305. Left: M3-S4/M3-S5 frontend.
- 2026-12-13 — M3-S4 closed: screen 39 chart of accounts (`Frontend/sadat-erp/src/app/features/accounts/*`: tree with search in the URL, guide lines per level + separator per account type, panel, rename, «⋯» deactivate/activate D115, «+ حساب فرعي» under the selected account D117 with treasury/bank kind D116, export via the dialog's new `whole` mode), `AccountingPermissions` + nav + route, VAT rate field on screen 75 and `vatRate` required on the PUT, `ChartOfAccounts` «افتح» in the change log; backend `allowsCashOrBank` on `GET /api/accounts/{id}`. Belal tested every scenario. Left: M3-S5 (entry screen, entries list, statement + «عرض الحركة»).
- 2026-12-15 — M3-S5 closed: screen 38 manual entry (`features/journal/entry-page.*`, `journal-form.ts`: draft/post/delete, live balance D121, read-only posted/system D119, reverse by reason), entries list (`journal-list-page.*`, URL filters, export with `layout` via new `ExportChoice`), statement page (`features/accounts/statement-page.*`, D120, export + A4 print) and «عرض الحركة» on screen 39; shared `shared/ui/combobox` (D118) with locked rows; backend lookup lists the accounts under a matching parent (`AccountService.LookupAsync`, `AccountLookupDto.IsPostable`, D122). 313/313, frontend 324/324. Belal tested. Left: M4-S1.
- 2026-12-15 — M4-S1 closed: contract `Docs/docs/contracts/M4.md` approved (categories, products, warehouses, `StockMovements` + `IStockLedger`, transfers `TR-`, counts `CNT-` with adjustment entry, opening-stock import, `Inventory.*` permissions, endpoints, messages, 14 review points). Decisions D123–D128. Left: M4-S2.
- 2026-12-18 — M4-S2 closed: `api/product-categories`, `api/products` (`ProductsController`, `ProductService`, `ProductImportDefinition` — D131, `ProductCodes`, `StockLevels`, `ExportColumnKind.Quantity`), `api/warehouses` (`WarehousesController`, `WarehouseService`, default moved in one transaction), inventory lookups (`InventoryLookupService`, 4 endpoints in `LookupsController`); old inventory code deleted (D130). New queries checked once on the dev DB. Build 0 errors, 337/337. Commits `f871578`…`615848f`. Left: M4-S3.
- 2026-12-18 — M4-S3 closed: `StockMovement` + guard interceptor + migration `M4StockMovements`, quantities `decimal(18,3)` (D124); `IStockLedger`/`StockLedger` (weighted average, out at average, D127 freeze, low-stock alert); old purchase/sales services on the ledger (D126), `OutSince`, code lock D133; opening stock import (`OpeningStockService`, `OpeningStockImportDefinition`, 4 endpoints, D132); `StockController` card + `StockCardDocument` print + export. Each part checked on the dev DB by a temporary rolled-back test. Build 0 errors, 350/350. Commits `c8fb8a0`…`b922879`. Left: M4-S4.
- 2026-12-18 — M4-S4 (backend, 6 parts): transfers + slip, warehouse deactivation (C13), stock counts + approval + sheet/export/import, stock matrix; D134–D137; migrations `M4StockTransfers`, `M4StockCounts`. Build 0 errors, 380/380, 105 checks on a throwaway DB. Closed with Belal's OK; next: the two NuGet security updates, then M4-S5.
- 2026-12-18 — M4-S5 closed: Microsoft packages 10.0.16 (3 CVEs); screens 31 and 32 in `features/products/`, shared `shared/products/`, `shared/export/open-pdf.ts`, `shared/text/numbers.ts`; image endpoint outside the rate limit; D138–D139. Backend 0 errors, 380/380; frontend 339/339. Belal tested in the browser. Commits `0713c03`, `61b69d6`, `1e088f5`. Left: M4-S6.
- 2026-12-19 — M4-S6 closed: screens 35 (`features/warehouses/`: cards, add/edit, deactivate, opening stock) and 30 (`features/stock/`: matrix, filters, export); shared `pageOf` in `createListQuery`, `pinned` column, `doneNote`, `whole` export; D140–D142 (D142 not carried out). Backend 0 errors, 380/380; frontend 352/352. Belal tested in the browser. Commits `0b6be6b`, `4aa4cfe`. Next: M4-S7.
- 2026-12-19 (Claude Code) — M4-S7 and M4-S8 closed: transfers with requests (D143–D150) and the stock count screens (D151–D152). M4 complete; M5-S1 explained.
- 2026-12-19 (Claude Code) — M5-S1 closed (Belal approved the contract): `Docs/docs/contracts/M5.md`; D11, D153–D158; paper only; commit `a308fe3`. Next: M5-S2.
- 2026-12-19 (Claude Code) — M5-S2 closed (backend): `api/customers`, `api/suppliers`, tables `Customers`/`Suppliers`, `PhoneNumbers`, `OptionalEmailUserValidator`, optional email in `PUT /api/me`; old party code deleted. Build 0 errors, 457/457; services checked on a copy of the dev DB, no signed-in request tried yet. Commits `2d0215a`, `73b5ddb`, `abf0adb`. Next: M5-S3.
- 2026-12-20 (Claude Code) — M5-S3 closed (backend): plumbers, points wallets and ledger, `api/plumbers`, points endpoints, imports of customers/suppliers/plumbers and opening balances. Build 0 errors, 552/552; services checked on a scratch DB (dropped), no signed-in request tried. Commits `99a034e`…`c11fc2c`. Next: M5-S4.
- 2026-12-22 (Claude Code) — M5-S4 done and confirmed by Belal: customers list, file, imports; swapped Arabic letters accepted and governorate/city lists in the import templates (`features/customers`, `ImportList.cs`, `PartyRegions.cs`). Backend 557/557, frontend 398/398. Next: M5-S5.
- 2026-12-22 (Claude Code) — M5-S5 closed and confirmed by Belal: screens 28 and 29, suppliers and balances imports (`features/suppliers`). Frontend 413/413, backend unchanged. Commit `dee96a8`. Next: M5-S6.
- 2026-12-23 (Claude Code) — M5-S6 closed and confirmed by Belal, and M5 with it: plumbers list, file, import, bulk logins (`features/plumbers`, `POST /api/plumbers/accounts`), «+ مستخدم جديد» for customer and plumber. Backend 561/561, frontend 425/425. Commit `da8b361`. Next: M6-S1.
- 2026-12-23 (Claude Code) — M6-S1 closed: purchases contract approved (`Docs/docs/contracts/M6.md`, D15, D164–D173), M6 in 7 sessions, return-screen prototype (`Docs/docs/ui/added/PurchaseReturn.html`). No code. Next: M6-S2.
- 2026-12-23 (Claude Code) — M6-S2 done: purchase tables (migration `M6PurchaseInvoices`), draft, list, export, line import, supplier lookup; old purchase code deleted; 618 tests, checked on the dev DB in a rolled-back transaction.
- 2026-12-23 (Claude Code) — M6-S3 done: purchase confirm preview, confirm, cancel (direct and by approval), details, keeper receipt slip; system account 5.7. 630 tests, run with real commits on a temporary copy of the dev DB. Next: M6-S4.
- 2026-12-23 (Claude Code) — M6-S4 done: purchase returns (draft, confirm, cancel direct and by approval), `Purchase.HasReturns`, four printed papers, supplier purchases summary and list columns; migration `M6PurchaseReturns`. 708 tests, run with real commits on a temporary copy of the dev DB. Next: M6-S5.
- 2026-12-23 (Claude Code) — M6-S5 coded: purchase invoices list and draft form with live totals, warnings and Excel lines; `GET /api/lookups/vat-rate`. 451 frontend + 708 backend tests; seen in the browser with mock data only. Waiting for Belal's test. Next: M6-S6.
