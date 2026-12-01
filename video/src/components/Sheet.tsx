import React from "react";
import { colors, fonts } from "../theme";

type Props = {
  /** File or command name, set in the title block. */
  title: string;
  /** Figure reference printed at the right of the title block. */
  figure: string;
  width?: number;
  children: React.ReactNode;
  style?: React.CSSProperties;
};

/** A pinned sheet with a drawing-style title block; replaces window chrome for code and CLI output. */
export const Sheet: React.FC<Props> = ({ title, figure, width = 1500, children, style }) => (
  <div
    style={{
      width,
      background: colors.sheet,
      border: `2px solid ${colors.ink}`,
      ...style,
    }}
  >
    <div
      style={{
        display: "flex",
        justifyContent: "space-between",
        padding: "14px 28px",
        borderBottom: `1.5px solid ${colors.ink}`,
        fontFamily: fonts.mono,
        fontSize: 22,
        letterSpacing: 3,
        textTransform: "uppercase",
        color: colors.graphite,
      }}
    >
      <span>{title}</span>
      <span>{figure}</span>
    </div>
    <div
      style={{
        padding: "30px 40px",
        fontFamily: fonts.mono,
        fontSize: 34,
        lineHeight: 1.5,
        color: colors.ink,
        whiteSpace: "pre-wrap",
      }}
    >
      {children}
    </div>
  </div>
);
