import React from "react";
import { AbsoluteFill, useCurrentFrame, useVideoConfig } from "remotion";
import { Em, Heading } from "../components/Heading";
import { Paper } from "../components/Paper";
import { Sheet } from "../components/Sheet";
import { colors, fonts } from "../theme";

// Starter policy from docs/getting-started.md, trimmed to the lines that matter on screen.
const lines = [
  "version: 1",
  "layers:",
  "  - id: Domain",
  "  - id: Application",
  "    allowedDependencies: [Domain]",
  "  - id: Infrastructure",
  "    allowedDependencies: [Domain, Application]",
  "rules:",
  "  AG002: error",
  "gate:",
  "  failOn: error",
];

const CHARS_PER_SECOND = 55;
const START = 30;

/** Keys in ink, values in graphite, the rule and its severity in red pencil. */
const Line: React.FC<{ text: string }> = ({ text }) => {
  const m = text.match(/^(\s*-?\s*)([A-Za-z0-9]+)(:)(.*)$/);
  if (!m) return <>{text}</>;
  const [, indent, key, colon, rest] = m;
  const isRule = /^AG\d+$/.test(key);
  return (
    <>
      {indent}
      <span style={{ fontWeight: 500, color: isRule ? colors.red : colors.ink }}>{key}</span>
      {colon}
      <span style={{ color: isRule ? colors.red : colors.graphite }}>{rest}</span>
    </>
  );
};

export const Policy: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const typed = Math.max(0, Math.floor(((frame - START) / fps) * CHARS_PER_SECOND));

  let remaining = typed;
  const shown = lines.map((line) => {
    const take = Math.max(0, Math.min(line.length + 1, remaining));
    remaining -= line.length + 1;
    return line.slice(0, Math.min(line.length, take));
  });
  const activeLine = shown.findIndex((s, i) => s.length < lines[i].length);

  return (
    <Paper plate={3}>
      <AbsoluteFill style={{ padding: "130px 150px 0" }}>
        <Heading eyebrow="Make intent executable" index="01" size={112}>
          Define the boundaries <Em>once.</Em>
        </Heading>
        <Sheet title="architecture.guardian.yaml" figure="Fig. 1" width={1180} style={{ marginTop: 40 }}>
          {lines.map((full, i) => (
            <div key={i} style={{ minHeight: 42, display: "flex", fontSize: 29 }}>
              <span style={{ width: 64, color: colors.rule, fontFamily: fonts.mono, userSelect: "none" }}>
                {String(i + 1).padStart(2, "0")}
              </span>
              <span>
                <Line text={shown[i]} />
                {i === activeLine ? <span style={{ color: colors.red }}>▌</span> : null}
              </span>
            </div>
          ))}
        </Sheet>
      </AbsoluteFill>
    </Paper>
  );
};
