import React from "react";
import { AbsoluteFill } from "remotion";
import { Em, Heading } from "../components/Heading";
import { Paper } from "../components/Paper";
import { Sheet } from "../components/Sheet";
import { Tag } from "../components/Tag";
import { TypeWriter, typingFrames } from "../components/TypeWriter";
import { useEnter, useProgress } from "../components/motion";
import { colors, fonts } from "../theme";

type Props = { scanCommand: string };

const CMD_START = 24;
const CMD_SPEED = 90;
const DIAG_FRAMES = 14;

// Diagnostic text is abridged for legibility. The AG002 headline comes from
// docs/concepts/diagnostics.md; the Evidence/Remediation lines follow the format and
// wording that ConsoleRenderer prints.
const diagnostic = [
  { color: colors.red, text: "Shop.Application/Checkout.cs(7,33): error AG002: Layer 'Application' must not depend on layer 'Infrastructure'." },
  { color: colors.graphite, text: "  Evidence: project 'Shop.Application' depends on 'Shop.Infrastructure'" },
  { color: colors.graphite, text: "  Remediation: Remove or invert the dependency to respect the configured layer matrix." },
];

export const Scan: React.FC<Props> = ({ scanCommand }) => {
  const cmdEnd = CMD_START + typingFrames(scanCommand.length + 2, CMD_SPEED);
  const summary = useEnter(cmdEnd + DIAG_FRAMES * 4 + 10);
  const exit = useEnter(cmdEnd + DIAG_FRAMES * 4 + 30);

  return (
    <Paper plate={4}>
      <AbsoluteFill style={{ padding: "130px 150px 0" }}>
        <Heading eyebrow="Evidence, not opinions" index="02" size={128}>
          Every violation <Em>shows its work.</Em>
        </Heading>
        <Sheet title="~/shop — archguard" figure="Fig. 2" width={1620} style={{ marginTop: 48 }}>
          <div style={{ fontSize: 27, whiteSpace: "nowrap" }}>
            <span style={{ color: colors.graphite }}>$ </span>
            <TypeWriter text={scanCommand} start={CMD_START} charsPerSecond={CMD_SPEED} />
          </div>
          <div style={{ fontSize: 26, marginTop: 22, minHeight: 168 }}>
            {diagnostic.map((d, i) => (
              <DiagLine key={i} color={d.color} text={d.text} at={cmdEnd + i * DIAG_FRAMES} />
            ))}
          </div>
          <div style={{ ...summary, fontSize: 30, marginTop: 14 }}>
            Analysis completed: 1 diagnostic(s). <span style={{ color: colors.red, fontWeight: 500 }}>Gate failed.</span>
          </div>
        </Sheet>

        <div style={{ ...exit, display: "flex", alignItems: "center", gap: 36, marginTop: 44 }}>
          <Tag tone="stamp" size={30}>
            Exit code 1
          </Tag>
          <div style={{ fontFamily: fonts.mono, fontSize: 24, letterSpacing: 3, textTransform: "uppercase", color: colors.graphite }}>
            Deterministic &nbsp;/&nbsp; SARIF + JSON reports
          </div>
        </div>
      </AbsoluteFill>
    </Paper>
  );
};

const DiagLine: React.FC<{ color: string; text: string; at: number }> = ({ color, text, at }) => {
  const p = useProgress(at, at + 10);
  return <div style={{ opacity: p, color, transform: `translateX(${(1 - p) * -16}px)` }}>{text}</div>;
};
