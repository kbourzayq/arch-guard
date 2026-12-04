---
name: add-rule
description: "Checklist for adding or changing an Arch Guard rule (AG, ASP, EF or ABP) across Core, Analysis, tests and docs. Use when asked to add, rename or change a rule."
disable-model-invocation: true
---

# Add or change a rule

Rule IDs come from the canonical catalog in the project roadmap; never invent or renumber one.

1. **Core**: put the rule and its facts in `src/ArchitectureGuardian.Core` (`Rules/` or `Frameworks/<Pack>/`), pure logic only. Register it in `RuleCatalog` or the pack's `*RuleCatalog`. Keep severity policy, gates and rendering out of the rule.
2. **Analysis**: if new facts are needed, extend the matching fact extractor (`Abp`, `AspNetCore`, `EntityFrameworkCore`) and convert Roslyn objects to Core data at that boundary. Wire it into `Orchestration/SolutionRules`.
3. **Determinism**: explicit ordering with ordinal comparisons so diagnostics and evidence are identical for the same snapshot and policy.
4. **Tests**: focused xUnit tests for the rule, plus failure and cancellation paths. Update `ArchitectureGuardian.ArchitectureTests` if a dependency boundary changes.
5. **Docs**: `docs/rule-catalog.md` (including the rule counts in its intro), `README.md`, and any pack doc under `docs/packs/` or `docs/rule-packs.md`.
6. **Compiler adapter**: only the rules listed in the catalog intro run in the compiler analyzer; do not claim whole-solution coverage there.
7. Add XML docs to every class and public member, then run `/verify-ci`.
