# Sadat Searm ERP — repo root (branch `fix/backend`)

ERP for a sanitary-ware manufacturer: sales/purchases, multi-warehouse inventory, double-entry accounting, HR/payroll, sales reps, and a plumber loyalty flow (inspection → warranty → points → coupons → payout).

## Paths (Claude Code is opened from the repo root)
| Name | Path |
|---|---|
| **Backend solution** (`BACKEND`) | `New folder (5)/AlSadat-Seram/AlSadat-Seram-Project/AlSadat-Seram/` (contains `AlSadat-Seram.slnx`) |
| Handoff / status | `PROJECT_CONTEXT.md` (repo root) |
| Refactor plan | `Docs/docs/refactor/PLAN.md` |
| Current step brief | the step's section in `Docs/docs/refactor/README.md` + `Docs/docs/refactor/PLAN.md` (`F0.md` is the only standalone brief) |
| **Tracker** (sessions + status) | `Docs/docs/refactor/TRACKER.xlsx` — one sheet per plan part, one row per session (goal, outputs, status, dates, commit) + a decisions sheet |
| **Change log** (explanation of every change) | `Docs/docs/refactor/README.md` — one section per session code |
| UI contract (text) | `Docs/docs/ui/README.md`, `Docs/docs/ui/SCREENS.md`, `Docs/docs/ui/screens/<Name>.dc.html` |
| UI contract (visual) | `Docs/design/screenshots/<Name>.png` (you can view these), `Docs/design/preview/index.html` (open in a browser) |
| Design tokens | `Docs/docs/ui/sr-tokens.css` (same as `Docs/design/sr.css`) |
| Requirements | `Docs/docs/requirements/` and `Docs/docs/inputs/` (customer stories PDF, `BACKEND_MODULE_ANALYSIS.md` — older analysis, the plan supersedes it) |
| **Frontend** (`FRONTEND`) | `Frontend/sadat-erp/` (new Angular app, D47) |
| Old Angular app | `New folder (6)/AlsadatUi` — **dropped**, never use it to infer behaviour |

Inside the docs, a path written as `docs/...` means `Docs/docs/...`, and code paths like `Infrastructure/...` are relative to `BACKEND`.

## Talk to Belal like this
- **Replies go to an HTML page** (the console breaks Arabic; agreed 2026-11-25): write every full reply to `claude-reply/index.html` (git-ignored, RTL, `code` isolated LTR) and change the version in both that page and `claude-reply/version.js`, so the open page reloads itself. In the console leave only a short English summary, the page path, and how to answer (e.g. `ok 1a 2b`).
- Reply in **Egyptian Arabic**; keep technical terms, code, file paths and identifiers in English.
- Explain step by step, in simple words. Give exact file paths for every change. Prefer surgical edits anchored to existing lines over whole-file rewrites.
- **When a session's work is done, hand it over running** (fixed rule, 2026-12-10): start the backend (`dotnet run --project AlSadat-Seram.Api --launch-profile http`, port 5036) and the frontend (`npx ng serve --port 4400`; 4200 and 4300 belong to Belal's other projects), check that both answer, and send **only the test scenarios** (steps + what should happen), no summary of what was coded. Belal does the testing in the browser. Build, unit tests and lint still run before handing over. Stop only the servers Claude started, before the next change that needs their files. **Backend-only sessions** (2026-12-12): Belal doesn't test them in Swagger — no Swagger scenarios and no running hand-over; build + tests are enough, and the scenarios are tested through the screens when that module's frontend session is done.

### Before starting ANY part (an F-step, a module, or a sub-part of one) — explain first, then wait
Before touching code, send Belal a short explanation and wait for his OK:
1. **الـ business:** what this part does for the real users (who uses it, which screens in `Docs/docs/ui`, which stories), in plain words with a concrete example (e.g. "المحاسب بيأكد فاتورة INV-1040 → المخزون بيقل والقيد بيتسجل").
2. **الوضع الحالي:** what the code does today and what's wrong or missing (with file paths).
3. **التعديلات:** what will change — entities/tables, endpoints, services, behaviour — and what gets removed.
4. **القرارات المطلوبة** (if any), each in the decision format below.

### Every decision — always show its impact
When a decision is needed, never decide silently. For each option give:
- **الاختيار:** what it is, in one line.
- **تأثيره على:** the database/data (tables, migrations, existing rows), the code (which layers/modules change), the UI/screens and the users' workflow, the other modules that depend on it, performance/security, and **how hard it is to change later** (easy / costly / practically irreversible).
- **ميزته وعيبه** in one line each.
Then give **your recommendation + what would change your mind**, and wait for his choice. After he decides, record it (see checkpoints).

## Read before any work (in this order)
1. `PROJECT_CONTEXT.md` — status, decisions, in-progress work, known issues. **Update it at the end of every session** (`/handoff`).
2. `Docs/docs/refactor/PLAN.md` — critical issues C1–C16, foundation F0–F16, modules M1–M14, decisions D0–D15. The "القرارات" section is authoritative.
3. The current step: its section in `Docs/docs/refactor/README.md` and in `PLAN.md` (`python tools/tracker.py next` shows the session).
4. For anything screen-related: `Docs/docs/ui/README.md` → grep `Docs/docs/ui/SCREENS.md` → open the `.dc.html` / screenshot.

## Source of truth
- **The new UI is the contract.** The backend is refactored to serve it, module by module (backend complete → that module's frontend → next module).
- If code, plan and UI disagree: the UI wins for *what*, the plan wins for *how*; flag the conflict before coding.

## Backend layout (`BACKEND`)
```
AlSadat-Seram.slnx
├─ Domain/                 entities, enums, Common/ (Result<T>, PermissionCatalog, *Permissions) — no dependencies
├─ Application/            DTOs, Services.contract/ (interfaces)
├─ Infrastructure/         Data/ (AppDbContext, DbInitializer), Migrations/, Repositories/, UnitOfWork/, Services/ (ServiceManager, LocalizationServices/…), Authorization/
├─ AlSadat-Seram.Api/      Controllers (BaseApiController), Middlewares/, Program.cs
└─ Tests/Application.UnitTests/
```
Onion rule: dependencies point inward.

## Commands (run inside `BACKEND`)
```bash
cd "New folder (5)/AlSadat-Seram/AlSadat-Seram-Project/AlSadat-Seram"
dotnet build AlSadat-Seram.slnx
dotnet test AlSadat-Seram.slnx
dotnet tool restore                      # dotnet-ef pinned in AlSadat-Seram.Api/dotnet-tools.json
dotnet ef migrations add <Name> -p Infrastructure -s AlSadat-Seram.Api
```
Secrets (JWT key, connection string `ConnectionStrings:con`, seed password) come from **user secrets** — never from committed `appsettings*.json`.

## Decisions already taken (do not reopen without Belal)
- **D0** No live data → one fresh baseline migration; old migrations and unused tables get dropped.
- **D1** Target **.NET 10 LTS** — done in F1-S1 (all projects `net10.0`, Microsoft packages 10.0.x).
- **D2** Keep **`ServiceManager` + `GenericRepository` + `UnitOfWork`**. No MediatR. **No AutoMapper** (removed in F1-S1, D19): map by hand with extension methods in `Application/Mappings`, prefer `.Select()` projections for reads.
- **D3** Permissions: token carries `userId` + `SecurityStamp` only. `PermissionAuthorizationHandler` reads {stamp, isActive, effective permissions} per request from `HybridCache` (memory L1 + Redis L2). Permission change → evict that user's entry (no logout). Stamp changes only on password change/reset, deactivate, lock, "logout all devices" → kills sessions. TTL 5 min safety net. Redis down → read DB, never allow-all. Access token 10–15 min. Frontend reads `GET /me/permissions`.
- **D4** One `ApprovalRequests` table + one handler per request type.
- **D9** Account codes stay dotted (`1.1.3`) with numeric sort. Use `SystemAccountCode` lookups, never magic ids (`8`, `10`).
- **D16** Roles are removed entirely (done in M1-S2, D69): no role tables, no role in the token; `ApplicationUser.IsSuperAdmin` replaces the `Admin` role, and only a super_admin may edit a super admin's account.
- **D17** Customer initial password = phone number + first letter of the full name (as written); phone is required, unique and the login id; the user must change it at first login (`ApplicationUser.MustChangePassword` column since M1-S2 → `must_change_password` token claim → `PasswordChangeRequiredFilter`).
- **D20** Migrations are applied automatically at API startup in **every** environment (`MigrateAsync()` before the seed). EF Core 9+ takes an exclusive DB lock during `Migrate`, so several instances starting together are safe; the price is that the API's DB user needs DDL rights in prod (revisit when the Azure pipeline is set up).
- **D21** The database never cascades deletes: `AppDbContext.DisableDatabaseCascades` (last call in `OnModelCreating`) turns every `Cascade` FK into `ClientCascade`, with no exception since M1-S3 (`UserPermissions` replaced by `UserPermissionOverrides`; the permission catalog has no cascade, D71). Don't add a database cascade to business data.
- **D22** Every failure carries `code` (the message key; `ErrorCodes.FromStatus` when there is only a literal message) and `traceId`. `messageKey` is not serialized.
- **D23** Paged reads return `PagedResult<T>` (`items, page, pageSize, totalCount, totalPages`); requests use `page`/`pageSize`, max 100.
- **D24** `ex.Message` must not reach the client: a rewritten service rethrows (after rollback) so `ExceptionHandlingMiddleware` logs it and returns 500. Old services are cleaned in their module, not before.
- **D25** `PendingModelChangesWarning` is not ignored: a model change needs its migration before the API starts.
- **D26** No bulk move of old controllers. Each module reviews its own controllers and rewrites only the endpoints its screens need on `BaseApiController.HandleResult` + `PagedResult<T>`; the rest are deleted. `PagedList`, `ApiResponse` and `PaginationParams` are deleted with the last module that uses them.
- **D27** Legacy `CreateBy`/`UpdateBy`/`DeleteBy` and their dates are filled by name from the token (`AuditFieldsInterceptor`); the client can't set them. New entities implement `IAuditedEntity`. Each module unifies the names when it is rewritten.
- **D28–D30** Change log = `AuditEntries`: one row per change with JSON before/after, plus service events through `IAuditTrail`; opt-in with `[Audited]` (each module marks its entities, never tokens/passwords/salaries); append-only (interceptor guard + DB trigger).
- **D31–D34** Document numbers come only from `IDocumentNumberService.NextAsync(DocumentType)`, called inside the document's transaction (gapless, one running counter per type, `INV-0001` = prefix + at least 4 digits). Never `SO{Id}`, `Random`, or a number from the client. Entities that move money/stock carry `[Timestamp] RowVersion`; a conflict is `DbUpdateConcurrencyException` → 409 `Common.ConcurrencyConflict`.
- **D35–D38** Journal entries are written only through `IJournalPostingService` (`PostAsync` / `ReverseAsync`, inside the caller's transaction, `JE-` number, `SourceType`/`SourceId`); old writers move to it in their module. A posted entry and its lines are never modified or deleted (`PostedJournalGuardInterceptor`); a reversal is a new entry dated on its own day, at most one per entry.
- **D39–D42** Approvals go through one `ApprovalRequests` table: a module submits with `IApprovalService.SubmitAsync`; each type has an `IApprovalHandler` (decide permission, card built live in one batch per type, approve inside the same transaction, reject needs a reason). At most one pending request per (type, subject). Nobody decides their own request except `super_admin`. Bulk approve = one transaction per request, per-item results. Real types come with their modules.
- **D5, D43, D44** Notifications go only through `INotificationPublisher` (to users or to a permission's holders), saved in the caller's transaction and pushed on SignalR (`/hubs/notifications`) only after commit. The text is a message key + args rendered in the reader's language; the push carries `{ id, unreadCount }` and the client reads the item. A type the user muted is not created; approval requests can't be muted.
- **D7, D8, D45, D46** New Excel code uses ClosedXML only (EPPlus/ExcelDataReader go in M9). Files go through `IFileStorage` (local disk now, Azure Blob at deploy) + `Attachments`. Exports stop at 5000 rows (400) until background jobs (F14). QuestPDF Community license. Prints/exports go through `IDocumentPrinter` / `IExportService` on `PrintDocumentBase`; files only through `IAttachmentService` (owner-scoped, no public endpoint); two-language names through `ILocalizedName` + `LocalizedNames`.
- **D47–D49** Frontend in `Frontend/sadat-erp/` (Angular 22, standalone, zoneless, signals, OnPush). Translations with `@angular/localize`: one build per language (`ar` source, `en` XLF), switching language reloads into the other build; missing translations fail the build. Own components on the design tokens + Angular CDK — no Material/PrimeNG.
- **D50–D52** Tokens: access token in memory only; refresh token in `localStorage` («افتكرني») or `sessionStorage` — until M1, where it moves to an HttpOnly cookie (D50 b). Sidebar items have an optional `permission`; empty = visible to all until the module adds its code (D51). The real login screen is built in FE-S2 on the current login API (D52).
- **D53–D56** Drawers and modals open from `DrawerService` / `ModalService` / `ConfirmService` on CDK `Dialog`, each drawer/modal its own component (D53 b). `ToastService` + `sr-toast` (D54). `sr-field` takes `error` as text, no forms library inside; forms approach chosen at the first real form (D55). `seg`/`tabs`/`switch` are shared components (D56).
- **D57–D60** `sr-table` takes column definitions + `srCell` templates (D57 a). A list's filters/page live in the URL via `ListQuery` (D58). Export dialog: Excel/PDF, page / all filtered / selected, column choice, no PNG, >5000 rows disabled with the reason until F14; module export endpoints take `format`, filters, `columns`, `ids` or `page` (D59). The import engine (backend) and the import review screen are built in FE-S4 (D60 b). Import keeps nothing between review and confirm: the browser re-sends the file (D61 a); valid rows are added in one transaction, the rest come back as skipped (D62 a). A module imports through `IImportService` + its own `IImportDefinition<TRow>`.
- **D63–D68 (M1-S1)** Roles go entirely in M1, no temporary policies: old `[Authorize(Roles=…)]` endpoints become super_admin-only (a handler lets `super_admin` pass `RolesAuthorizationRequirement`) until their module rewrites them; `Admin` → `IsSuperAdmin` (D63 c). M1 permission codes live in a new `Admin` module: `Admin.Users` (View, Update, Delete▲, Export), `Admin.UserPermissions` (View, Update▲), `Admin.PermissionCategories` (View, Create, Update▲, Delete▲), `Admin.PermissionRequests.Approve`▲, `Admin.PasswordResets.Approve`▲; `HR.Employees.AssignPermissions`/`RevokeSessions` are deleted (D64 a). Nobody changes their own permissions or category except super_admin, and nobody grants (or edits a category holding) a permission they don't hold (D65 a). A temporary password is created and shown once only by `POST /api/users/{id}/temporary-password`, which closes the pending `PasswordReset` request in the same transaction; its approvals card has no approve button (D66 a). «+ New user» picks the type and goes to that module's form; no create endpoint in M1 (D67 a). Redis is optional: without `ConnectionStrings:redis` `HybridCache` is memory-only (D68 a).
- **D69–D70 (M1-S2)** M1-S2 builds the categories tables (+7 seed categories, no endpoints) and removes roles entirely, DB and code, as contract §1.7 says (D69 c). The 4 old endpoints on the deleted `HR.Employees.AssignPermissions`/`RevokeSessions` codes use `Admin.UserPermissions.View`/`Update` and `Admin.Users.Delete` until the contract endpoints replace them (D70 a).
- **D71–D73 (M1-S2)** The permission catalog (modules, screens, permissions) is fixed system-wide — no screen adds or deletes them, only per-user grant/removal — so the catalog chain has no DB cascade (D71). Role fields leave the employee/representative DTOs; new users get their type's seed category, changed later from the Users screen (D72 a). `AuthResponse` carries `isSuperAdmin` instead of `role` (D73 a).
- **D74–D76 (M1-S3)** M1-S3 = everything about permissions (overrides, cache, token, login §2.1, catalog, categories, user permissions, permission requests), M1-S4 = the account (users list, suspend, forgot/temporary password, `/me`, preferences, badges) (D74 a). M1-S3 also adapts the frontend `core/auth/` so login keeps working (D75 a). The stamp/suspended check runs in `JwtBearerEvents.OnTokenValidated` for every request with a token → 401 `Auth.SessionExpired`; the permission handler checks the permission only (D76 a).
- **D77–D80 (M1-S4)** Users deleted by the old employee/representative screens (`IsDeleted`) show in the users list as suspended with a fixed reason, and reactivate is disabled for them (D77 b). An approval card's link is `{ kind, id }`; the frontend maps `kind` to its route (D78 a). `forgot-password` answers after a fixed minimum time so timing doesn't reveal the account (D79 a). All 7 parts in M1-S4 (D80 a). WhatsApp comes as one sending channel for the whole system in its own foundation session before M13 (official Meta API preferred); until then the admin sends the temporary password himself (D81 a).
- **D82–D85 (M1-S5)** Theme/language buttons save to the account at once when signed in (D82 a). Until the first save of preferences the device's choice stays: `GET /api/me/preferences` returns `isSaved`, and the first save stores every current choice (D83 b). All forms use Angular Signal Forms (`@angular/forms/signals`) — settles D55 (D84 a). Changing my username or phone needs the current password (D85 b).
- **D86–D87 (approved in M1-S5, coded in M1-S6)** The 100 requests/minute limit counts per signed-in user, per IP only for anonymous requests (D86 a). A new password equal to the current one is refused, so a temporary password can't be kept (D87 a).
- **D88–D90 (M1-S6)** Changing a user's permission category saves by itself after a confirm, apart from the permission cells (D88 a). The category list (`GET /api/permission-categories`) is readable with `Admin.Users.View` or `Admin.PermissionCategories.View` (D89 a). Before the forbidden page the frontend reads `GET /api/me/permissions` again, so a just-granted permission opens the page; live updates over SignalR come with M13 (D90 a).
- **D91–D93 (M1-S7)** Saving a category deletes its users' exceptions that its new cells make pointless (a grant it now gives, a revoke of what it no longer has), with a line in each user's history (D91 a). A category is renamed and deleted from a «⋯» menu on its card in screen 12 (D92 a). A category has an optional English name (D93 a).
- **D94–D96 (M1-S8)** A forgotten-password request has «اعمل كلمة مرور مؤقتة» in its own row of the approvals center, on the same `temporary-password` endpoint; still no «approve» (D94 a, extends D66). The approvals center has «مستنية» and «اتردّ عليها» on one list endpoint, `GET /api/approvals?view=Decided` (D95 a). Sensitive permissions may be in a bulk approve; its confirm names them (D96 b).
- **D97–D101 (M2-S1)** M2 permissions are one screen each: under «الإدارة» `Regions`, `CompanyProfile`▲, leave types and holidays, `ChangeLog`▲; under HR `Departments`. The 6 old Governorates/Cities codes go and their holders get Regions by migration (D97 a). A public holiday is one row with from/to dates (D98 a). Whoever has the change-log permission sees all of it (D99 a). Departments get a small page «الموارد البشرية ← الأقسام», not in the design (D100 a). Seed: the 27 governorates and the main cities in Arabic and English, including Sadat City; the rest by import (D101 a).
- **D102 (M2-S1)** M2 contract review: the «موظف HR» category gets Departments and leave types/holidays automatically; `TaxCard` stays `14` until edited on the screen; 4 leave types are seeded into an empty table; a past holiday stays editable until M9; the regions import adds cities only (an unknown governorate is a row error).
- **D103 (M2-S3)** The regions Excel import ships with the regions screen in M2-S3, not in M2-S4.
- **D104 (M2-S3)** Dates are picked with our own `sr-date` (`shared/ui/date`: CDK overlay calendar in the UI language, week from Saturday, value `yyyy-MM-dd`), never the browser's `input type=date`.
- **D105–D107 (M2-S4)** A list's date filter is two `sr-date` fields «من»/«لحد» in the filter bar, `from`/`to` in the URL — no preset chip (D105 b). A change-log line with several fields shows the first two + «و N كمان» that expands the row (D106 a). Departments are added and edited inline in their row (D107 a).
- **D10, D108–D110 (M3-S1)** One VAT rate in `CompanyProfile` (starts 14%), the invoice's starting value and editable on the invoice; purchase-tax and sales-tax system accounts (D10 b). Journal entries list and account statement are built on our list pattern though not in the design (D108 a). Accounting permissions: `Accounting.Accounts` (View, Create, Update, Export), `Accounting.JournalEntries` (View, Create, Post, Reverse▲, Export) (D109 a). A posted manual entry is reversed directly by a `Reverse`▲ holder with a reason, no approval; document entries are reversed from their document (D110 a).
- **D111 (M3-S1)** M3 contract review, all 9 points (a): no account delete (rename/deactivate only); «محاسب» gets every accounting code except Reverse▲; the `JE-` number is taken at posting only (drafts have none); no manual sub-accounts under customers/suppliers/rep custody; deactivating needs a zero balance and no active children; statement and journal list open on the current month; VAT rate field on screen 75; expense parents `5.3`/`5.4`; payroll/loan account codes stay wrong until M9 (C9).
- **D112–D113 (M3-S3)** The posted-entry guard also blocks adding a line to a posted entry, as the contract says; old screens that write the entry then its lines fail until their modules (D112 c). The `M3JournalEntries` migration deletes every old entry without a `JE-` number; no legacy-entry handling in new code (D113 a).
- **D114–D117 (M3-S4)** «عرض الحركة» is hidden on screen 39 until M3-S5 adds the statement page with it (D114 a). An account is deactivated/activated from a «⋯» menu in its panel (D115 a). `GET /api/accounts/{id}` returns `allowsCashOrBank`, and the add modal asks «عادي / خزنة / بنك» only then (D116 a). «+ حساب فرعي» adds under the account selected in the tree, disabled with its reason otherwise (D117 a).
- **D118–D121 (M3-S5)** Pickers that search the server use the shared `sr-combobox` (`shared/ui/combobox`), for accounts now and customers/suppliers/products later; each customer/supplier/rep keeps its own chart account (D118 a). A posted or system entry opens read-only on screen 38 at `/accounts/journal/{id}` (D119 a). «عرض الحركة» is its own page `/accounts/statement/{id}` (D120 a). The balance card shows the difference only, no guess of the wrong line (D121 a). An account picker's search also lists the accounts under a parent whose name or code matches, the parent shown as a locked row with its reason (`isPostable: false`) (D122 b).
- **D123–D127 (M4-S1)** Inventory permissions in a new `Inventory` module: `Products` (View, Create, Update, Import, Export), `ProductCategories` (View, Manage), `Warehouses` (View, Create, Update, Deactivate▲), `Stock` (View, ViewCost, Export), `Transfers` (View, Create), `StockCounts` (View, Create, Approve▲); the keeper category gets all but cost, approve and deactivate (D123 a). Quantities are `decimal(18,3)` everywhere — stock, movements, transfers, counts, purchase, and sales/inspection items move off `int` (D124 b). Opening stock comes by an Excel import per warehouse (product, quantity, unit cost): opening-balance movements + one entry Dr Inventory / Cr Opening balances, only for a product with no movement in that warehouse (D125 a). In M4-S3 the old purchase/sales services move `Stock` only through `IStockLedger`; the rest waits for M6/M7 (D126 a). A warehouse under a running count accepts no movement at all (sales, purchases, transfers in/out, returns) until the count is approved or cancelled; difference = counted − book (D127 b, changes one line of screen 34).
- **D128 (M4-S1)** M4 contract review, all 14 points (a): «near the minimum» = up to 125% of it; a product code is locked after its first movement; one-level categories (the import no longer creates a missing one — D131); «محاسب» views all inventory screens + cost + export, «أمين مخزن» edits products/categories/warehouses/opening stock; only costs are hidden without `ViewCost` (selling price shown); the printed count sheet is blind (no book quantity); approval needs every line counted; the count's starter may approve with `Approve`▲; a transfer is confirmed at once, never cancelled, no receipt step; transfers and counts lists on our list pattern; opening stock under `Warehouses.Update`; low-stock alert to the keeper (else `Warehouses.Update` holders); the «N pieces = coupon» line hidden until M12; the count screen loads all lines without paging.
- **D129–D130 (M4-S2)** Warehouse deactivate/activate/deactivate-preview are built in M4-S4 with transfers, none in M4-S2 (D129 a). The 5 old inventory controllers (`Product`, `Store`, `Stock`, `Transaction`, `WarehouseInventory`), their 6 services and DTOs are deleted in M4-S2; `StockMovementCalculator` and the old transfer tables stay until M4-S4 (D130 a).
- **D131 (M4-S2)** An import never creates what it refers to: an unknown product category in the products import is a row error (`ProductCategory.NotFound`, an inactive one `ProductCategory.Inactive`) — add it from its tab first; likewise any import that names a product (opening stock) refuses an unknown one (D131 a).
- **D132–D133 (M4-S3)** The opening-stock journal entry (`JournalSourceType.OpeningStock`) carries `SourceId` = the warehouse id, so it opens the warehouse (D132 a). A product code locks after its first stock movement or its first invoice line, even a draft (D133 a).
- **D134–D137 (M4-S4)** All six parts (transfers, transfer slip, warehouse deactivation, counts, count approval, matrix) stay in M4-S4 (D134 a). The stock ledger holds a shared lock on the warehouse rows until its transaction ends, and starting/closing a count or deactivating a warehouse takes an exclusive one first, so no movement slips past a count (D135 a). When every line of a count is counted, the holders of `Inventory.StockCounts.Approve` get one notification per count (D136 b, extends the contract). The old transfer tables are dropped and `StockTransfers`/`StockTransferLines` created fresh (D137 a).
- **D138–D139 (M4-S5)** Product images show in the list: the browser shrinks them to 800px before upload, rows load them as they come into view, and `GET /api/products/{id}/image` is outside the 100/min limit but still needs sign-in (D138 a). Test data for the stock card is created by Claude through the API on the dev DB (D139 a).
- **D140–D142 (M4-S6)** A warehouse card has «تعديل», «المخزون ←» and a «⋯» with the opening stock and deactivate, locked with its reason when it can't (D140 a). The stock matrix has a search box, not in the design (D141 a). Test data by Claude through the API (D142 a) was not carried out: signing in with the seed password needs Belal's OK first.
- **Hosting** Azure (Azure Managed Redis in prod). Dev: API + Redis on the same machine (Redis in Docker/WSL).

## Mandatory coding rules (every touched method complies — no grandfathering)
1. **Result pattern:** every endpoint returns `Result<T>` via `BaseApiController.HandleResult`. No business exceptions; unexpected errors go through `ExceptionHandlingMiddleware`.
2. **Localization:** every user-facing message is a key in `LocalizationResources` with **both `ar` and `en`**. No hardcoded strings.
3. **Identity from the token, never the client:** no `createdBy`/`updateBy`/`userId`/`employeeEmail`/role names from DTOs.
4. **Authorization:** a touched controller moves from `[Authorize(Roles=...)]` to `[Authorize(Policy = XPermissions.Y)]` in the same change, or you flag why not. `super_admin` claim is the bypass. `Permission.Code` is immutable. Don't invent permission codes for a module before it's reviewed with Belal.
5. **DTOs only** in/out of controllers; reads use `.Select()` projections, no N+1.
6. **Money and stock are atomic with their journal entry** (one transaction). Confirmed documents are reversed, never edited or hard-deleted.
7. Validation with DataAnnotations (FluentValidation is referenced but unused — ask before using it).
8. Async all the way, constructor injection only, XML `<summary>` on public interfaces/methods, no magic numbers, no dead code.
9. EF Core: never set an FK from an unsaved entity's navigation — insert first, then link.
10. Excel: ClosedXML; pre-format text columns before writing; sanitize at export, not at save.

## Way of working
- One step per session. For each step: `git status` → read the code it touches → **explain business + changes + decisions (above) and wait for OK** → implement in small parts → build + test → `/handoff`.
- Quality over speed. Read the actual code before every recommendation; don't trust notes over code.
- **Who does what — two modes, same rules.** Claude **commits and pushes to `fix/backend` after every finished part** (Belal approved this as the standard way of working). Never claim a build passed unless a real build output says so.
  - **Claude Code on Belal's PC (main mode since 2026-11-25):** Claude works directly in `C:\Users\b.zakaria\Desktop\SR`. Start with `git status` + `git pull origin fix/backend` (stop and ask if there are local changes you didn't make). Claude runs `dotnet build` / `dotnet test` / `dotnet ef` itself, from `BACKEND`, and reads the output — no log files needed. Scripts meant for Belal can be run by Claude with `powershell -ExecutionPolicy Bypass -File <script>` after Belal's OK. Commit and push with Belal's git (never force-push).
  - **claude.ai / cloud session:** Claude works on its own clone. If NuGet is blocked there, Belal runs `sync-and-build.ps1` and Claude reads `pull.log` / `build.log` / `test.log` (UTF-16) from the PC.
- **Tracker updates:** always through `tools/tracker.py` (it keeps the formatting, validation and summary formulas): `python tools/tracker.py next | show <code> | add <code> --sheet … --before … | session <code> --status … --start today --end today --commit <hash> --notes "…" | decision <Dn> --status اتقرر --choice "…" --date today --session <code> --impact "…"`. On Windows use `py -3` if `python` is missing; it needs `pip install openpyxl` once. If Python isn't installed, ask Belal to install it (`winget install Python.Python.3.12`) — don't edit the xlsx another way.
- Commit messages: `<session code>: <what changed>` (e.g. `F0-S1: stop accepting role names from employee DTOs`). Never force-push. Don't commit files outside the session's scope.
- Never overwrite or commit Belal's uncommitted local work; if a part needs a file he has changed locally, stop and ask first.

## Checkpoints — save progress little by little (the usage limit can end a session at any moment)
Work in **small parts** (one issue, one entity, one endpoint, one screen — roughly ≤ 30 minutes of work each). **After every part**, before starting the next one, update the `## Checkpoint` section at the top of `PROJECT_CONTEXT.md` — without being asked:
- **Step:** the current step (e.g. `F0`) and the part just finished.
- **Done in this step:** a ticked list of finished parts, with the files touched.
- **In progress / next part:** exactly what comes next, specific enough that a fresh session can continue without asking (file, method, what's left).
- **Uncommitted changes:** files changed and not committed yet, and whether the build passes.
- **Decisions taken in this step:** decision + chosen option + date (also add lasting ones to the Decisions table and to this file).
- **Open questions** waiting for Belal.
**With every checkpoint also update:**
- `Docs/docs/refactor/TRACKER.xlsx` — via `tools/tracker.py`: the session's row: الحالة (لم يبدأ / جاري / متوقف / خلص), dates, Commit, notes; the decisions sheet if a decision was taken. Never retype the summary formulas.
- `Docs/docs/refactor/README.md` — the session's section: before implementing write it as «مخطط» (business, current state, planned changes, decisions); after implementing rewrite it with what actually changed (files, behaviour, removed things), the commits, and **how Belal can verify it** (endpoint + request, or screen + steps). Add a section for any session that doesn't have one.
- A session is «خلص» only when its goal in the tracker is met and Belal confirmed the build/tests pass on his side.
Also checkpoint right after Belal answers a decision, and before any long operation (migration, package upgrade, big refactor).
Keep the checkpoint short — overwrite it, don't append history. `/handoff` at the end of the session moves a one-line summary into the Session log and clears the checkpoint for the next step.
A new session always starts by reading the Checkpoint and continuing from "In progress / next part" — never redo finished parts.
