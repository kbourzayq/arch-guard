import React from "react";
import { AbsoluteFill } from "remotion";
import { colors, fonts, MARGIN, SCENE_COUNT } from "../theme";

type Props = {
  /** 1-based plate number shown in the running footer. */
  plate: number;
  children: React.ReactNode;
};

const pad = (n: number) => String(n).padStart(2, "0");

/**
 * The page every scene is printed on: paper tone with a faint static grain, a hairline
 * frame with crop marks, and a running footer in the manner of a drawing sheet.
 */
export const Paper: React.FC<Props> = ({ plate, children }) => (
  <AbsoluteFill style={{ background: colors.paper }}>
    {children}

    {/* Static paper grain; multiplied so it only ever darkens the paper slightly. */}
    <AbsoluteFill style={{ mixBlendMode: "multiply", opacity: 0.28, pointerEvents: "none" }}>
      <svg width="100%" height="100%">
        <filter id="grain">
          <feTurbulence type="fractalNoise" baseFrequency="0.85" numOctaves="2" seed="7" />
          <feColorMatrix values="0 0 0 0 0.35  0 0 0 0 0.3  0 0 0 0 0.2  0 0 0 0.9 0" />
        </filter>
        <rect width="100%" height="100%" filter="url(#grain)" />
      </svg>
    </AbsoluteFill>

    {/* Hairline frame */}
    <div
      style={{
        position: "absolute",
        inset: MARGIN - 24,
        border: `1.5px solid ${colors.ink}`,
        pointerEvents: "none",
      }}
    />

    {/* Running footer */}
    <div
      style={{
        position: "absolute",
        left: MARGIN,
        right: MARGIN,
        bottom: MARGIN - 6,
        display: "flex",
        justifyContent: "space-between",
        fontFamily: fonts.mono,
        fontSize: 20,
        letterSpacing: 3,
        textTransform: "uppercase",
        color: colors.graphite,
      }}
    >
      <span>Architecture Guardian</span>
      <span>
        Plate {pad(plate)} / {pad(SCENE_COUNT)}
      </span>
    </div>
  </AbsoluteFill>
);
