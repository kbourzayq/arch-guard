import React from "react";
import { AbsoluteFill, interpolate, spring, useCurrentFrame, useVideoConfig } from "remotion";
import { Logo } from "../components/Logo";
import { Paper } from "../components/Paper";
import { Tag } from "../components/Tag";
import { useEnter } from "../components/motion";
import { colors, fonts } from "../theme";

// Explicit lines keep the rag deliberate; the last two words are set in red italic.
const lines: { word: string; em?: boolean }[][] = [
  [{ word: "A" }, { word: "passing" }, { word: "build" }],
  [{ word: "can" }, { word: "still" }, { word: "violate", em: true }],
  [{ word: "your", em: true }, { word: "architecture.", em: true }],
];

export const Hook: React.FC = () => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const logo = useEnter(0);
  const stamp = useEnter(60);
  let index = 0;

  return (
    <Paper plate={1}>
      <AbsoluteFill style={{ padding: "150px 150px 0" }}>
        <div style={{ ...logo, display: "flex", alignItems: "center", gap: 22 }}>
          <Logo size={64} />
          <div style={{ fontFamily: fonts.mono, fontSize: 26, letterSpacing: 4, textTransform: "uppercase", color: colors.ink }}>
            Architecture Guardian
          </div>
        </div>

        <div style={{ marginTop: 70, fontFamily: fonts.serif, fontSize: 200, lineHeight: 0.98, letterSpacing: -3, color: colors.ink }}>
          {lines.map((line, li) => (
            <div key={li} style={{ display: "flex", gap: 44 }}>
              {line.map(({ word, em }) => {
                const p = spring({ frame: frame - 8 - index++ * 5, fps, config: { damping: 200 }, durationInFrames: 22 });
                return (
                  <span
                    key={word}
                    style={{
                      opacity: p,
                      transform: `translateY(${interpolate(p, [0, 1], [40, 0])}px)`,
                      fontFamily: em ? fonts.serifItalic : fonts.serif,
                      color: em ? colors.red : colors.ink,
                    }}
                  >
                    {word}
                  </span>
                );
              })}
            </div>
          ))}
        </div>
      </AbsoluteFill>

      <div style={{ ...stamp, position: "absolute", right: 150, top: 150 }}>
        <Tag tone="ink" size={30}>
          Build succeeded · 0 errors
        </Tag>
      </div>
    </Paper>
  );
};
