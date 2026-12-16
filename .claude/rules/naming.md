# Naming

Applies to API routes, domain entities, services, files, and data fields.

- Prefer **singular** entity names: `<entity>.service`, `/api/<entity>`.
- Use the canonical short term for a concept, never a synonym. Canonical terms and
  their approved short forms live in `.doc/glossary.md`.
- Keep route and file names aligned with the domain name they serve.
- Do not introduce a second word for a concept that already has one. Document a
  new shared term in `.doc/glossary.md` before using it broadly.
