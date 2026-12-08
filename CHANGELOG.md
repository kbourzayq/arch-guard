## v0.6.0 (2026-12-08)

### BREAKING CHANGE

- analyze_solution and analyze_changes responses replace
truncated and truncationHint with offset and nextOffset.
- SARIF partialFingerprints use the key
architectureGuardian/v2 with ag-baseline-v2 values, so code-scanning tools
track existing alerts as new once.
- MCP analysis responses return at most five evidence facts
per finding by default; pass maxEvidencePerFinding for more.
- policies that select classified rules at the gate
threshold no longer fail on potential or runtime-validation-required
findings unless gate.failOnPotential is true.
- baseline files are written as schema version 2, which
earlier Architecture Guardian versions cannot read. Version-1 files still
load and match by their original fingerprint.

### Feat

- **mcp**: page oversized analysis results instead of truncating them
- **mcp**: truncate oversized analysis responses explicitly
- **mcp**: add a summary mode to analysis tools
- **mcp**: filter analysis diagnostics by rule, module and severity
- **mcp**: cap evidence per finding in analysis responses
- **policy**: accept known coverage gaps with a required reason
- **policy**: gate only on proven findings unless failOnPotential
- **website**: enhance homepage and shared docs theme

### Fix

- **reporting**: label SARIF partial fingerprints with their algorithm
- keep stack traces of unexpected failures for operators
- **analyzer**: report YamlDotNet binding conflicts as AG000
- **claude**: pin the context7 MCP server version
- **ci**: pin GitHub Actions to commit SHAs
- **analyzer**: report pack manifest errors on the manifest file
- **analysis**: report shared coverage issues once per run
- **baselines**: fingerprint constraint identity, not configured values

### Refactor

- wrap C# lines longer than 160 characters
- **rules**: share project-pair collection across AG001-AG003

### Perf

- **analyzer**: reuse the parsed YAML policy across compilations
- **mcp**: keep the MSBuild workspace warm between analyze_solution calls

## v0.5.0 (2026-11-21)

### Feat

- **rule-packs**: add the ABP Framework rule pack (#110)
- **rule-packs**: add EF Core rules EF001–EF003 (#109)
- **rule-packs**: add ASP.NET Core rules ASP001–ASP005
- **rule-packs**: add the Vertical Slice rule pack
- **rule-packs**: add the Modular Monolith rule pack
- **rule-packs**: add the Clean Architecture rule pack
- **policy**: add versioned rule packs and extends composition

### Fix

- **cli**: stream discovery reports to disk (#112)

## v0.4.1 (2026-11-20)

### Fix

- **security**: require trust before SDK resolution and protect change snapshots

## v0.4.0 (2026-11-08)

### Feat

- **skills**: add reviewed architecture onboarding
- **cli**: add installation and policy doctor diagnostics (#98)
- **discovery**: add deterministic architecture policy proposals
- **website**: add consumer documentation portal

### Fix

- **docs**: pin public documentation to published releases
- **mcp**: correct oversized-response recovery guidance (#95)

## v0.3.0 (2026-10-29)

### Feat

- **performance**: add benchmark budgets and opt-in local telemetry
- **policy**: share YAML and enable repository validation
- **agents**: add architecture skill and installation-first guides

### Fix

- **analyzers**: inspect function-pointer aliases for MVP release

## v0.2.0 (2026-10-27)

### Feat

- **distribution**: add verified NuGet packaging and releases
- **ci**: add independent architecture quality gates (#79)
- **reporting**: export versioned JSON and SARIF reports
- **analysis**: add full-context Git change analysis
- **baselines**: add stable fingerprints and new-violation gates
- **mcp**: explain violations with evidence and remediation (#65)
- **mcp**: expose solution and change analysis tools
- **mcp**: expose architecture and rule context (#63)
- **mcp**: add read-only stdio server (#62)
- **rules**: enforce domain infrastructure references
- **rules**: enforce forbidden assembly and namespace references (#59)
- **rules**: enforce cross-module implementation boundaries
- **analyzers**: add compiler adapter and semantic test harness
- **skills**: add reviewed issue-to-PR workflow
- **cli**: add policy-driven scan inspect and explain commands
- **rules**: detect AG003 module dependency cycles
- **rules**: enforce AG002 layer dependencies
- **rules**: enforce AG001 module dependencies
- **analysis**: extract dependency edges and evidence graph
- **analysis**: implement F05 normalized repository model
- **analysis**: implement F04 workspace loading
- **configuration**: implement F03 versioned YAML policy
- **core**: define shared rule and analysis contracts
- **core**: establish .NET solution and component boundaries

### Fix

- **analysis**: preserve nameof and deconstruction semantics
- **tests**: stabilize workspace fixtures across SDKs and Windows
- **analysis**: preserve MSBuild context and generator diagnostics
- **cli**: use async output and own console cancellation
- **ci**: preserve LF line endings on Windows
