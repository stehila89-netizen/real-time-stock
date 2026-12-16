---
paths:
  - "frontend/**"
---

# Angular (frontend/)

Works together with `ui-and-styling.md` (Tailwind v4, tokens, sonner/lucide rules) — that file wins on styling.

## Components
- Angular latest, **standalone** components only, `ChangeDetectionStrategy.OnPush`, signals for state, `@if`/`@for` control flow.
- Component files use the `.component` suffix (`portfolio.component.ts`), although the Angular CLI default is now suffix-less; do not let `ng generate` rename the convention.
- **Every component is three files**: `x.component.ts`, `x.component.html`, `x.component.scss`. Always `templateUrl` and `styleUrl`; never inline `template` or `styles`.
- The `.scss` file exists for the three-file rule and for scoped nesting only. Styling is Tailwind utility classes in the `.html`. Do not use it for tokens, and do not add inline `style` attributes. Do not add other `.css` files; the single global file is `frontend/src/globals.css`.
- Component-owned logic only in `.ts`; HTTP and SignalR live in services under `src/app/core/`.

## Models
- Every interface/type/enum is in `src/app/models/` in a file named `<name>.model.ts`, singular (`position.model.ts`).
- Models mirror the backend DTOs. When a DTO changes, change the model in the same task.

## Folder layout
`src/app/core/` (api, signalr), `src/app/shared/` (reusable components), `src/app/models/`, `src/app/features/<domain>/` where the folder name is the singular domain term: `portfolio`, `watch`, `rule`, `trade`, `import`.

## Hebrew and RTL
- `<html lang="he" dir="rtl">`. All user-facing text is Hebrew, written directly in templates (no i18n library in the MVP).
- Use logical utilities only: `ms-*`, `me-*`, `ps-*`, `pe-*`, `text-start`, `text-end`, `start-*`, `end-*`. Never `ml-*`, `mr-*`, `left-*`, `right-*`, `text-left`.
- Numbers, tickers and prices stay left-to-right inside RTL text: wrap in `dir="ltr"` or use `<bdi>`.
- Responsive from mobile up; tables become stacked cards below `md`.

## Angular Material
- Use Angular Material for tables, dialogs, forms, expansion panels. Use the prebuilt theme from the package and override `--mat-sys-*` tokens in `:root` of `globals.css`; do not add a new theme stylesheet.

## Consistent design across screens
- Every screen has the same header: title, then page actions. **"Add" buttons are always at the top** of the screen or section, never at the bottom.
- Collapsible sections always use `mat-expansion-panel`, same header layout, same default (expanded) state.
- Same icon for the same concept everywhere (`ui-and-styling.md` icon rule; package `@lucide/angular`).
- Loading, empty and error states look the same on every screen. Toasts via `sonner`, short and action-oriented.

## Live data
- One SignalR connection service in `core/`, exposing signals/observables; screens never create their own connection.
- Show the quote's `asOf` time; mark stub data as demo.

## Checks before done
`npm run typecheck`, `npm run lint`, `npm test`, `npm run test:e2e` all pass. No semicolons (see `code-style.md`).
