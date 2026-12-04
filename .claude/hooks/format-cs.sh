#!/usr/bin/env bash
# PostToolUse: format the edited C# file so `dotnet format --verify-no-changes` stays green in CI.
# Fail-soft: a missing pinned SDK (global.json disables roll-forward) must not block editing.
f=$(jq -r '.tool_input.file_path // empty')
case "$f" in *.cs) ;; *) exit 0 ;; esac
cd "${CLAUDE_PROJECT_DIR:-.}" || exit 0
dotnet format ArchitectureGuardian.slnx --include "$f" --no-restore --verbosity quiet >&2 \
  || echo "format-cs hook: dotnet format failed for $f (is SDK from global.json installed?)" >&2
exit 0
