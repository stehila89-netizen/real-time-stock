# UI and Styling

## Libraries
- Toasts: `sonner` (in Angular: `ngx-sonner`) — keep them concise and action-oriented.
- Icons: Lucide (in Angular: `@lucide/angular`; `lucide-angular` does not support Angular 22) —
  reuse the same icon name for the same concept across features.

## Styling engine
`frontend/` is styled with **Tailwind CSS v4** (via `@tailwindcss/postcss`),
with a single `globals.css`. Use utility classes. Do not add new `.css` files
and do not use inline styles.

## Design tokens
- Prefer CSS variables for colors, spacing, sizing, and other shared tokens.
- Declare tokens in `:root` in `globals.css` and expose them to utilities via
  `@theme inline`.
- Use nested CSS only where it improves scoping and readability.
