import React from "react";
import { colors, fonts } from "../theme";
import { useEnter } from "./motion";

type Props = {
  /** Plate label above the headline, e.g. "Make intent executable". */
  eyebrow: string;
  index: string;
  children: React.ReactNode;
  size?: number;
  delay?: number;
};

/** Left-aligned editorial headline with a ruled eyebrow; `<em>` renders as red italic. */
export const Heading: React.FC<Props> = ({ eyebrow, index, children, size = 128, delay = 0 }) => {
  const enter = useEnter(delay);
  return (
    <div style={{ ...enter, width: "100%" }}>
      <div
        style={{
          display: "flex",
          alignItems: "center",
          gap: 24,
          fontFamily: fonts.mono,
          fontSize: 24,
          letterSpacing: 4,
          textTransform: "uppercase",
          color: colors.ink,
        }}
      >
        <span style={{ color: colors.red }}>{index}</span>
        <span>{eyebrow}</span>
        <div style={{ flex: 1, height: 1.5, background: colors.ink }} />
      </div>
      <div
        style={{
          marginTop: 18,
          fontFamily: fonts.serif,
          fontSize: size,
          lineHeight: 1.0,
          letterSpacing: -1,
          color: colors.ink,
        }}
      >
        {children}
      </div>
    </div>
  );
};

/** Red italic emphasis for headline words. */
export const Em: React.FC<{ children: React.ReactNode }> = ({ children }) => (
  <span style={{ fontFamily: fonts.serifItalic, color: colors.red }}>{children}</span>
);
