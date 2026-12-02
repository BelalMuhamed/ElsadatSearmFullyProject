# Sadat Searm ERP — frontend

Angular 22 (standalone, zoneless, signals, OnPush). The UI contract is `Docs/docs/ui/` (screens, tokens); the plan is `Docs/docs/refactor/PLAN.md`.

## Commands
```bash
npm start              # dev server, Arabic (RTL)
npm run start:en       # dev server, English (LTR)
npm run build          # production: dist/sadat-erp/browser/ar and /en
npm test               # unit tests (Vitest)
npm run lint           # ESLint (no `any`, OnPush, signals)
npm run extract-i18n   # refresh src/locale/messages.xlf after adding i18n texts
```

## Languages (D48)
Arabic is the source language: write texts in Arabic with `i18n` attributes in templates and `$localize` in code.
English lives in `src/locale/messages.en.xlf`. A missing English translation fails the build.
Each language is its own build under `/ar/` and `/en/`; switching language reloads into the other build.

## Folders
- `src/app/core/` — app-wide services: `api/` (`ApiClient`, `ApiError`, `apiInterceptor`), `auth/` (session, tokens D50, guards), theme, language, title.
- `src/app/shared/` — presentational components and pipes (`sr-*`).
- `src/app/layout/` — shell, sidebar (`nav/nav-items.ts` = the menu and its routes), topbar (FE-S2).
- `src/app/features/<module>/` — one folder per module.
- `src/styles/` — design tokens (dark + light) and base styles.

## API and session (FE-S2)
- Call the backend only through `ApiClient` (`get/post/put/delete<T>(path)`): it returns the envelope's `data`; any failure is an `ApiError` (`message`, `code`, `traceId`, `fieldErrors`, `offline`).
- The dev server proxies `/api` to `http://localhost:5036` (`proxy.conf.json`): run the API first.
- Tokens (D50 a, until M1): access token in memory only; refresh token in `localStorage` with «افتكرني», else `sessionStorage`. A 401 triggers one shared refresh, then the call is repeated.
- A new screen: replace its placeholder route in `app.routes.ts` (generated from `layout/nav/nav-items.ts`) and give its menu item a `permission` once the module has the code (D51).
