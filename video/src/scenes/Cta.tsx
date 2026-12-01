import React from "react";
import { AbsoluteFill } from "remotion";
import { Logo } from "../components/Logo";
import { Paper } from "../components/Paper";
import { Tag } from "../components/Tag";
import { TypeWriter } from "../components/TypeWriter";
import { useEnter } from "../components/motion";
import { colors, fonts } from "../theme";

type Props = { version: string; docsUrl: string; tagline: string };

export const Cta: React.FC<Props> = ({ version, docsUrl, tagline }) => {
  const logo = useEnter(0);
  const head = useEnter(10);
  const tag = useEnter(24);
  const foot = useEnter(120);
  const install = `dotnet tool install --global ArchitectureGuardian.Cli --version ${version}`;

  return (
    <Paper plate={7}>
      <AbsoluteFill style={{ padding: "130px 150px 0" }}>
        <div style={logo}>
          <Logo size={84} />
        </div>
        <div
          style={{ ...head, marginTop: 36, fontFamily: fonts.serif, fontSize: 164, lineHeight: 0.98, letterSpacing: -3, color: colors.ink }}
        >
          Keep the boundaries
          <br />
          <span style={{ fontFamily: fonts.serifItalic, color: colors.red }}>in view.</span>
        </div>
        <div style={{ ...tag, marginTop: 28, fontFamily: fonts.serifItalic, fontSize: 44, color: colors.graphite, maxWidth: 1400 }}>
          {tagline}
        </div>

        <div style={{ marginTop: 40, paddingTop: 22, borderTop: `2px solid ${colors.ink}`, fontFamily: fonts.mono, fontSize: 31, color: colors.ink, whiteSpace: "nowrap" }}>
          <span style={{ color: colors.graphite }}>$ </span>
          <TypeWriter text={install} start={50} charsPerSecond={55} />
        </div>

        <div style={{ ...foot, marginTop: 26, display: "flex", alignItems: "center", gap: 36 }}>
          <div style={{ fontFamily: fonts.mono, fontWeight: 500, fontSize: 32, color: colors.ink, borderBottom: `3px solid ${colors.red}` }}>
            {docsUrl}
          </div>
          <Tag tone="ink" size={22}>
            Open source · MIT
          </Tag>
        </div>
      </AbsoluteFill>
    </Paper>
  );
};
