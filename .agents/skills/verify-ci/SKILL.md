---
name: verify-ci
description: "Run the Arch Guard CI gates locally (locked restore, Release build, format check, tests) from the repository root and report the first failing gate. Use when asked to verify, check or run CI for a code, project or dependency change."
disable-model-invocation: true
---

# Verify CI locally

Run these from the repository root, in order, stopping at the first failure:

```sh
dotnet restore ArchitectureGuardian.slnx --locked-mode
dotnet build ArchitectureGuardian.slnx --configuration Release --no-restore
dotnet format ArchitectureGuardian.slnx --verify-no-changes --no-restore
dotnet test ArchitectureGuardian.slnx --configuration Release --no-build --no-restore -m:1
```

- Do not bypass locked restore, warnings-as-errors or boundary tests to get green.
- `global.json` pins the SDK with `rollForward: disable`. If the SDK is not installed, report that the gates could not run; do not edit `global.json`.
- Report which gates passed, the first failure with its output, and any gate skipped.
- State that this is local verification, not a GitHub Actions run.
