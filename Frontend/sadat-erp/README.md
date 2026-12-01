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
- `src/app/core/` — app-wide services (theme, language, later API/auth).
- `src/app/shared/` — presentational components and pipes (`sr-*`).
- `src/app/layout/` — shell: sidebar, topbar (FE-S2).
- `src/app/features/<module>/` — one folder per module.
- `src/styles/` — design tokens (dark + light) and base styles.
