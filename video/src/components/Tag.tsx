import React from "react";
import { colors, fonts } from "../theme";

type Props = {
  children: React.ReactNode;
  /** ink: outlined label · solid: inked-in label · stamp: red rubber stamp, slightly crooked. */
  tone?: "ink" | "solid" | "stamp";
  size?: number;
  style?: React.CSSProperties;
};

/** Square-cornered mono label; the stamp tone is reserved for violations. */
export const Tag: React.FC<Props> = ({ children, tone = "ink", size = 30, style }) => {
  const base: React.CSSProperties = {
    display: "inline-block",
    padding: `${size * 0.32}px ${size * 0.7}px`,
    fontFamily: fonts.mono,
    fontWeight: 500,
    fontSize: size,
    letterSpacing: size * 0.1,
    textTransform: "uppercase",
    whiteSpace: "nowrap",
  };
  const tones: Record<NonNullable<Props["tone"]>, React.CSSProperties> = {
    ink: { border: `2px solid ${colors.ink}`, color: colors.ink },
    solid: { background: colors.ink, color: colors.paper, border: `2px solid ${colors.ink}` },
    stamp: {
      border: `5px double ${colors.red}`,
      color: colors.red,
      transform: "rotate(-2.5deg)",
      mixBlendMode: "multiply",
    },
  };
  return <div style={{ ...base, ...tones[tone], ...style }}>{children}</div>;
};
