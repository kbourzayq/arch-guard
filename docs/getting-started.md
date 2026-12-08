# Getting started

Install the [published CLI](install.md#install-the-cli), then use this guide from
**your repository root** to define policy and run your first architecture gate.
The downloadable example below works with the installed CLI too.

## Check your own repository

### 1. Define the analysis scope

Choose a `.sln`, `.slnx` or C# `.csproj` input. Project inputs also load their
referenced projects. Place `architecture.guardian.yaml` in a directory containing
the input and every project in that scope, usually your repository root.

Every loaded project must match exactly one module and one layer. Referenced
projects and test projects need ownership too. Selectors are relative to the policy
directory and use `/` on every operating system. Unmatched projects, overlapping
ownership and selectors matching nothing are configuration errors.

### 2. Write a policy

You can first [discover a review-only proposal](discovery.md) from verified
inventory, or use the manual workflow below.
Discovery requires developer review and validation before manual adoption.
For guided ownership review, evidence and deliberate adoption choices, use the
optional [onboarding agent skill](onboarding.md).

For a repository with this layout:

```text
Shop.slnx
architecture.guardian.yaml
src/
  Shop.Domain/Shop.Domain.csproj
  Shop.Application/Shop.Application.csproj
  Shop.Infrastructure/Shop.Infrastructure.csproj
```

Start with:

```yaml
version: 1
modules:
  - id: Shop
    projects: ["src/**/*.csproj"]
layers:
  - id: Domain
    projects: ["src/Shop.Domain/*.csproj"]
  - id: Application
    projects: ["src/Shop.Application/*.csproj"]
    allowedDependencies: [Domain]
  - id: Infrastructure
    projects: ["src/Shop.Infrastructure/*.csproj"]
    allowedDependencies: [Domain, Application]
rules:
  AG002: error
  AG003: error
gate:
  failOn: error
```

Adapt the selectors to your real inventory. This policy permits Application → Domain
and Infrastructure → Application/Domain. It forbids the reverse cross-layer
dependencies. Same-layer dependencies are allowed. Only listed rules run; declaring
constraints does not implicitly enable a rule.

As the application grows, add [modules and public contracts](policy.md#dependency-permissions)
and enable the corresponding [rules](rule-catalog.md). The
[policy reference](policy.md) describes strict validation and editor schema setup.

### 3. Restore, inspect and scan

From **your repository root**, authorize its build logic before restoring or
loading projects. Replace `Shop.slnx` with your solution name:

```sh
dotnet restore Shop.slnx -p:Configuration=Release
archguard inspect Shop.slnx --policy architecture.guardian.yaml --configuration Release --trusted
archguard scan Shop.slnx --policy architecture.guardian.yaml --configuration Release --trusted
```

`inspect` lets you verify ownership and permissions before evaluating rules.
`scan` applies selected rules and evaluates the severity gate. For multi-targeted
inputs, restore the relevant context and add `--framework <tfm>` to inspect/scan;
repeat for each framework and configuration that your gate must cover.

### 4. Act on the result

Fix a forbidden dependency by moving the responsibility, depending on an allowed
contract, or inverting the dependency. Change policy when the intended architecture
changes. `explain AG002` prints the rule's title and documentation URL without
loading a workspace.

| Exit | What to do |
| --- | --- |
| `0` | The requested context completed and passed its severity gate. |
| `1` | Review the findings; the context completed but violated the gate. |
| `2` | Resolve the reported input or coverage problem and rerun before drawing a compliance conclusion. |

Missing SDKs, failed restore, compiler errors and incomplete extraction cannot
produce a passing scan. See [troubleshooting](troubleshooting.md).

## Add a CI gate

Provision the SDKs required by both the tool and your target repository and
install the [CLI package](install.md#install-the-cli). Restore the target in
the intended configuration, then invoke `archguard` as a normal pipeline step:

```sh
dotnet restore Shop.slnx -p:Configuration=Release
archguard scan Shop.slnx --policy architecture.guardian.yaml --configuration Release --trusted
```

Run this in the target repository root and let the pipeline fail on **either**
nonzero exit code. Do not turn exit `2` into a successful gate.
Use an execution environment whose build logic you authorize; `--trusted` is not
an isolation mechanism. Analysis does not restore packages for you.

For coding-agent access, continue with [MCP setup](mcp.md). For per-compilation
feedback, use the [compiler analyzer](compiler-analyzer.md) alongside the solution gate.

## Run the included example

Download and extract the [Clean Architecture sample](https://kbourzayq.github.io/arch-guard/examples/clean-architecture.zip).
It contains four package-free projects and a complete policy. Use an installed
.NET 10 SDK and CLI, review the build logic, and run these commands from the
extracted `CleanArchitecture` directory.

The Clean Architecture example contains Domain, Application, Infrastructure and
Host projects with a committed policy. Restore the same configuration you will scan:

```sh
dotnet restore CleanArchitecture.slnx -p:Configuration=Compliant
archguard scan CleanArchitecture.slnx --policy architecture.guardian.yaml --configuration Compliant --trusted
```

Expect a completed scan with zero diagnostics, `Gate passed` and exit code `0`.
The `--trusted` flag authorizes MSBuild execution for this repository-owned example.
For other inputs, make that trust decision before restoring or loading their projects.

Now select a committed configuration that makes Application depend on Infrastructure:

```sh
dotnet restore CleanArchitecture.slnx -p:Configuration=AG002
archguard scan CleanArchitecture.slnx --policy architecture.guardian.yaml --configuration AG002 --trusted
```

Expect one AG002 finding, source evidence, remediation, `Gate failed` and exit
code `1`. The input still compiles; the architecture policy rejects its dependency.
For module permissions and cycles, see the [examples and use cases](use-cases.md).

### See the same rule during a build

Use a fresh copy of the same download to try the published Roslyn analyzer.
Keep the existing `architecture.guardian.yaml`. The sample's `NuGet.Config`
clears all package sources because the CLI-only example is package-free.
To restore the analyzer, add this line **after** `<clear />` inside
`<packageSources>` (or use an approved feed that mirrors the package):

```xml
<add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
```

Add this item group inside the existing `<Project>` in
`Directory.Build.props`. Keep the sample's properties and build configurations.

```xml
<ItemGroup>
  <PackageReference Include="ArchitectureGuardian.Analyzers" Version="0.6.0" PrivateAssets="all" />
  <AdditionalFiles Include="$(MSBuildThisFileDirectory)architecture.guardian.yaml" />
</ItemGroup>
```

Run these commands from the extracted `CleanArchitecture` directory:

```sh
dotnet restore CleanArchitecture.slnx -p:Configuration=Compliant
dotnet build CleanArchitecture.slnx -c Compliant --no-restore

dotnet restore CleanArchitecture.slnx -p:Configuration=AG002
dotnet build CleanArchitecture.slnx -c AG002 --no-restore
```

The first build succeeds. The second fails with `error AG002` in
`Shop.Application/Checkout.cs`: `BypassPort` uses Infrastructure directly.
The compliant configuration uses the Domain interface `IOrderStore` instead.
In your code, depend on the allowed interface and wire up its implementation
at the composition root.

If your repo uses [central package management](compiler-analyzer.md#2-reference-the-analyzer-and-policy),
pin the same version in `Directory.Packages.props` and omit `Version` from the
package reference. If migrating from XML, [replace the XML AdditionalFile](compiler-analyzer.md#yaml-ownership-and-migration)
rather than including both policies.

### Review before turning on enforcement

Use the sample to check the workflow, then review your real repository's
[ownership with inspect](#3-restore-inspect-and-scan). Check that dependencies
point in the intended direction, decide which violations to fix, and review
any existing debt before choosing a [baseline](baselines.md) or
[an exact Git comparison base](changes.md). Keep a full solution gate in
[CI](ci.md): the compiler analyzer does not evaluate AG003 solution cycles,
and an analyzer build isn't a substitute for a complete scan. Scan exit code
`2` means compliance could not be established.

For assisted policy review, follow the separate
[onboarding agent skill](onboarding.md). Approve any policy or debt decision
before enabling enforcement.
