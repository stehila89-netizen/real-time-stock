---
name: database-schema
description: Change or bootstrap the database schema. Use when adding or altering a table, column, or index, writing a migration, or setting up a local database from scratch. Covers the schema.sql source of truth, core table shape, migration rules, and seed expectations.
---

# Database Schema

> This product is frontend-only with a mock data layer until a backlog task is
> explicitly marked `stack:full`. There is no database yet — apply this skill
> only when a task actually introduces or changes one.
>
> **StockDesk override:** the database is SQL Server LocalDB via EF Core, and **EF Core
> migrations are the source of truth** (see `.claude/rules/dotnet.md`). The `schema.sql`,
> `text`/`jsonb`/`timestamptz` shape below is Postgres-flavored and does not apply; keep
> only the ideas that fit (soft delete, UTC timestamps, idempotent seeds).

## Source of truth
`schema.sql` is a standalone bootstrap script for a full local setup. It creates
every table and index needed for a baseline, and contains idempotent seed inserts
for the baseline data.

## Core table shape
Every table starts from these columns; add domain columns after them.

| Column | Type |
|---|---|
| `id` | `text PRIMARY KEY` |
| `name` | `text NOT NULL` |
| `created_at` | `timestamptz NOT NULL DEFAULT now()` |
| `deleted_at` | `timestamptz NULL` |
| `data` | `jsonb NOT NULL DEFAULT '{}'::jsonb` |

## Migrations
- Keep migration files aligned with `schema.sql` intent.
- A schema change updates **both** the migration artifact and the bootstrap script —
  never one without the other.
- Prefer additive, reversible changes where practical.
- Name columns and tables per the naming rule: singular, using the canonical term
  from `.doc/glossary.md`.

## Tests
Migration-sensitive queries are a required coverage area — see the
`writing-tests` skill.
