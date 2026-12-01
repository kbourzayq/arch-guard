import React from "react";
import { AbsoluteFill } from "remotion";
import { Em, Heading } from "../components/Heading";
import { Paper } from "../components/Paper";
import { Tag } from "../components/Tag";
import { useEnter, useProgress } from "../components/motion";
import { colors, fonts } from "../theme";

const surfaces = [
  { n: "i", name: "CLI", where: "In CI", detail: "archguard scan", note: "Quality gate and exit codes" },
  { n: "ii", name: "MCP server", where: "For AI agents", detail: "archguard-mcp", note: "5 read-only tools" },
  { n: "iii", name: "Roslyn analyzer", where: "In your IDE", detail: "NuGet analyzer package", note: "Compiler-hosted feedback" },
];

export const Surfaces: React.FC = () => {
  const policy = useEnter(24);
  const rule = useProgress(40, 70);

  return (
    <Paper plate={5}>
      <AbsoluteFill style={{ padding: "130px 150px 0" }}>
        <Heading eyebrow="One policy, three surfaces" index="03" size={128}>
          Enforce it <Em>everywhere.</Em>
        </Heading>

        <div style={{ ...policy, marginTop: 64 }}>
          <Tag tone="solid" size={30}>
            architecture.guardian.yaml
          </Tag>
        </div>

        {/* A single ruled line the three columns hang from */}
        <div style={{ marginTop: 28, height: 2, background: colors.ink, width: `${rule * 100}%` }} />

        <div style={{ display: "flex", marginTop: 0 }}>
          {surfaces.map((s, i) => (
            <Column key={s.name} delay={60 + i * 10} last={i === surfaces.length - 1} {...s} />
          ))}
        </div>
      </AbsoluteFill>
    </Paper>
  );
};

const Column: React.FC<{
  n: string;
  name: string;
  where: string;
  detail: string;
  note: string;
  delay: number;
  last: boolean;
}> = ({ n, name, where, detail, note, delay, last }) => {
  const enter = useEnter(delay);
  return (
    <div
      style={{
        ...enter,
        flex: 1,
        padding: "34px 40px 0 0",
        marginRight: last ? 0 : 40,
        borderRight: last ? "none" : `1.5px solid ${colors.rule}`,
      }}
    >
      <div style={{ fontFamily: fonts.serifItalic, fontSize: 84, lineHeight: 1, color: colors.red }}>{n}.</div>
      <div style={{ fontFamily: fonts.mono, fontSize: 22, letterSpacing: 4, textTransform: "uppercase", color: colors.graphite, marginTop: 18 }}>
        {where}
      </div>
      <div style={{ fontFamily: fonts.serif, fontSize: 76, lineHeight: 1.05, color: colors.ink, marginTop: 6 }}>{name}</div>
      <div style={{ fontFamily: fonts.mono, fontSize: 26, color: colors.ink, marginTop: 22 }}>{detail}</div>
      <div style={{ fontFamily: fonts.serifItalic, fontSize: 38, color: colors.graphite, marginTop: 8 }}>{note}</div>
    </div>
  );
};
