// Shared by synchronization, configuration and production validation.
import { existsSync } from 'node:fs';
import { resolve } from 'node:path';
import { content } from './release-source.mjs';

export const site = 'https://arch-guard.bourzayq.com';
export const base = '/';
// Published docs and packages still link here; GitHub redirects it to the custom domain.
export const legacyUrl = 'https://kbourzayq.github.io/arch-guard/';
export const github = 'https://github.com/kbourzayq/arch-guard';
export const pagePath = (slug) => `${base}reference/${slug}/`;

export const sourceGroups = [
  { label: 'Getting Started', items: [
    ['docs/README.md', 'documentation', 'Start here · choose your path'],
    ['docs/install.md', 'installation', 'Installation'],
    ['docs/getting-started.md', 'getting-started', 'Quick start & first policy'],
    ['docs/discovery.md', 'discovery', 'Discover & review policy proposals'],
    ['docs/use-cases.md', 'examples', 'Examples & use cases'],
  ] },
  { label: 'Core Concepts', items: [
    ['docs/concepts/architecture-as-code.md', 'architecture', 'Architecture as code'],
    ['docs/concepts/modules-and-layers.md', 'repository-model', 'Modules, layers & contracts'],
    ['docs/yaml-guide.md', 'yaml-guide', 'Write a YAML policy'],
    ['docs/concepts/dependency-analysis.md', 'dependency-graph', 'Dependency analysis'],
    ['docs/concepts/diagnostics.md', 'shared-contracts', 'Diagnostics & outcomes'],
  ] },
  { label: 'Integrations', items: [
    ['docs/cli.md', 'cli', 'CLI commands & exit codes'],
    ['docs/compiler-analyzer.md', 'compiler-analyzer', 'Roslyn analyzers'],
    ['docs/mcp.md', 'mcp', 'MCP server'],
    ['docs/agent-workflow.md', 'agent-workflow', 'AI agent workflow'],
    ['docs/onboarding.md', 'onboarding', 'Reviewed agent onboarding'],
    ['docs/ci.md', 'ci', 'CI/CD quality gates'],
  ] },
  { label: 'Advanced', items: [
    ['docs/baselines.md', 'baselines', 'Baselines'],
    ['docs/changes.md', 'changes', 'Git change analysis'],
    ['docs/benchmarks.md', 'benchmarks', 'Benchmarks'],
    ['benchmarks/reports/analysis-macos-arm64.md', 'benchmark-results', 'Benchmark results', {
      title: 'BenchmarkDotNet results',
      description: 'Published latency, allocation and GC results, with hardware/runtime context and confidence intervals.',
    }],
    ['benchmarks/reports/discovery-report-macos-arm64.md', 'discovery-report-benchmark-results', 'Discovery report benchmark results', {
      title: 'Discovery report benchmark results',
      description: 'Buffered and streamed write timings and managed allocations for reports with 5,000 and 200,000 evidence locations.',
    }],
    ['docs/performance.md', 'performance', 'Performance & telemetry'],
    ['docs/workspace-loading.md', 'workspace-loading', 'Workspace loading'],
    ['docs/troubleshooting.md', 'troubleshooting', 'Troubleshooting'],
  ] },
  { label: 'Reference', items: [
    ['docs/policy.md', 'policy', 'YAML policies & public contracts'],
    ['docs/rule-packs.md', 'rule-packs', 'Rule packs & extends'],
    ['docs/packs/clean-architecture.md', 'pack-clean-architecture', 'Clean Architecture pack'],
    ['docs/packs/modular-monolith.md', 'pack-modular-monolith', 'Modular Monolith pack'],
    ['docs/packs/vertical-slice.md', 'pack-vertical-slice', 'Vertical Slice pack'],
    ['docs/packs/abp.md', 'pack-abp', 'ABP Framework pack'],
    ['docs/rule-catalog.md', 'rule-catalog', 'Rule catalog: AG, ASP, EF and ABP rules'],
    ['docs/reports.md', 'reports', 'JSON & SARIF reports'],
    ['docs/semantic-accuracy.md', 'semantic-accuracy', 'Engine coverage & limitations'],
  ] },
  { label: 'Project', items: [
    ['docs/releases.md', 'releases', 'Releases & compatibility'],
    ['CHANGELOG.md', 'changelog', 'Release notes'],
  ] },
];

// These legacy published sources predate the website's consumer-guide split.
const legacySources = { 'docs/install.md': 'README.md', 'docs/use-cases.md': 'docs/m1-demo.md' };
export function contentGroups(root, released = false) {
  if (!released) return sourceGroups;
  return sourceGroups.map((group) => ({ ...group, items: group.items.flatMap(([file, ...rest]) => {
    const source = existsSync(resolve(root, file)) ? file : legacySources[file];
    return source && existsSync(resolve(root, source)) ? [[source, ...rest]] : [];
  }) })).filter((group) => group.items.length > 0);
}
export const groups = contentGroups(content.root, content.kind === 'release');
export const pages = groups.flatMap((group) => group.items);
