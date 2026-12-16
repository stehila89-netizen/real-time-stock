# GitHub Copilot Instructions

The canonical agent instructions live in [AGENTS.md](../AGENTS.md). Follow them.

`AGENTS.md` imports its always-on rules with `@` lines, which Copilot does not resolve.
Also read these rule files — they apply to every task:

- [.claude/rules/code-style.md](../.claude/rules/code-style.md)
- [.claude/rules/naming.md](../.claude/rules/naming.md)
- [.claude/rules/ui-and-styling.md](../.claude/rules/ui-and-styling.md)
- [.claude/rules/git-workflow.md](../.claude/rules/git-workflow.md)
- [.claude/rules/safety.md](../.claude/rules/safety.md)
- [.claude/rules/market-data.md](../.claude/rules/market-data.md)
- [.claude/rules/angular.md](../.claude/rules/angular.md) — when working in `frontend/`
- [.claude/rules/dotnet.md](../.claude/rules/dotnet.md) — when working in `backend/`

This file exists only so GitHub Copilot auto-discovers the shared rules; do not
duplicate rule content here. When a convention changes, edit `AGENTS.md` (or the
relevant file under `.claude/rules` and `.doc/`), never this pointer — but keep the
list above in step when a rule file is added or removed.
