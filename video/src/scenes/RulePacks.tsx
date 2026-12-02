import React from "react";
import { AbsoluteFill } from "remotion";
import { Em, Heading } from "../components/Heading";
import { Paper } from "../components/Paper";
import { useEnter } from "../components/motion";
import { colors, fonts } from "../theme";

const packs = ["clean-architecture", "modular-monolith", "vertical-slice", "abp"];
const ruleGroups = [
  { ids: "AG001 – AG006", what: "Modules, layers, cycles" },
  { ids: "ASP001 – ASP005", what: "ASP.NET Core" },
  { ids: "EF001 – EF003", what: "EF Core ownership" },
  { ids: "ABP001 – ABP005", what: "ABP Framework" },
];

export const RulePacks: React.FC = () => (
  <Paper plate={6}>
    <AbsoluteFill style={{ padding: "130px 150px 0" }}>
      <Heading eyebrow="Built-in rule packs" index="04" size={128}>
        Framework-aware, <Em>out of the box.</Em>
      </Heading>

      <div style={{ marginTop: 54, display: "flex", alignItems: "baseline", gap: 30, flexWrap: "wrap" }}>
        <span style={{ fontFamily: fonts.mono, fontSize: 28, color: colors.graphite, ...useEnter(14) }}>extends: pack:</span>
        {packs.map((p, i) => (
          <Pack key={p} name={p} delay={20 + i * 8} />
        ))}
      </div>

      <div style={{ marginTop: 40, borderTop: `2px solid ${colors.ink}` }}>
        {ruleGroups.map((g, i) => (
          <Row key={g.ids} {...g} delay={60 + i * 10} />
        ))}
      </div>

      <div style={{ ...useEnter(110), fontFamily: fonts.serifItalic, fontSize: 44, color: colors.graphite, marginTop: 34 }}>
        Catches ABP mistakes that compile cleanly but fail or leak at runtime.
      </div>
    </AbsoluteFill>
  </Paper>
);

const Pack: React.FC<{ name: string; delay: number }> = ({ name, delay }) => (
  <span
    style={{
      ...useEnter(delay),
      fontFamily: fonts.mono,
      fontWeight: 500,
      fontSize: 32,
      color: colors.ink,
      borderBottom: `3px solid ${colors.red}`,
      paddingBottom: 2,
    }}
  >
    {name}
  </span>
);

const Row: React.FC<{ ids: string; what: string; delay: number }> = ({ ids, what, delay }) => (
  <div
    style={{
      ...useEnter(delay),
      display: "flex",
      alignItems: "baseline",
      padding: "16px 0",
      borderBottom: `1.5px solid ${colors.rule}`,
    }}
  >
    <div style={{ width: 520, fontFamily: fonts.mono, fontWeight: 500, fontSize: 38, color: colors.red }}>{ids}</div>
    <div style={{ fontFamily: fonts.serif, fontSize: 54, color: colors.ink }}>{what}</div>
  </div>
);
