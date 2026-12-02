import React from "react";
import { colors, fonts } from "../theme";
import { useEnter, useProgress } from "./motion";

const BOX_W = 380;
const BOX_H = 170;
const Y = 200;
const boxes = [
  { id: "Infrastructure", cx: 360, n: "03" },
  { id: "Application", cx: 960, n: "02" },
  { id: "Domain", cx: 1560, n: "01" },
] as const;

/**
 * Layer diagram drawn as an elevation: ink for what the policy allows, red pencil for the
 * reverse edge (Application → Infrastructure) that still compiles.
 */
export const BoundaryMap: React.FC<{ violationStart: number }> = ({ violationStart }) => {
  const draw = useProgress(violationStart, violationStart + 40);
  const head = useProgress(violationStart + 36, violationStart + 46);
  const hot = useProgress(violationStart + 40, violationStart + 56);
  const arcBottom = Y + BOX_H / 2;

  return (
    <svg width={1920} height={470} viewBox="0 0 1920 470" style={{ overflow: "visible" }}>
      <defs>
        <pattern id="hatch" width="14" height="14" patternUnits="userSpaceOnUse" patternTransform="rotate(45)">
          <line x1="0" y1="0" x2="0" y2="14" stroke={colors.ink} strokeWidth="1.2" opacity="0.35" />
        </pattern>
      </defs>

      {/* Allowed edges: ink, open arrowheads, annotated like a drawing */}
      {[
        [360 + BOX_W / 2, 960 - BOX_W / 2],
        [960 + BOX_W / 2, 1560 - BOX_W / 2],
      ].map(([x1, x2], i) => (
        <g key={i} stroke={colors.ink} strokeWidth={3} fill="none">
          <line x1={x1 + 6} y1={Y} x2={x2 - 6} y2={Y} />
          <path d={`M ${x2 - 30} ${Y - 16} L ${x2 - 6} ${Y} L ${x2 - 30} ${Y + 16}`} />
          <text
            x={(x1 + x2) / 2}
            y={Y - 22}
            textAnchor="middle"
            fontFamily={fonts.mono}
            fontSize={22}
            letterSpacing={3}
            fill={colors.graphite}
            stroke="none"
          >
            ALLOWED
          </text>
        </g>
      ))}

      {/* Violation: Application → Infrastructure, drawn in red pencil below the boxes */}
      <path
        d={`M 960 ${arcBottom + 6} C 960 ${arcBottom + 190}, 360 ${arcBottom + 190}, 360 ${arcBottom + 22}`}
        fill="none"
        stroke={colors.red}
        strokeWidth={5}
        strokeLinecap="round"
        pathLength={1}
        strokeDasharray={1}
        strokeDashoffset={1 - draw}
      />
      <path
        d={`M 338 ${arcBottom + 52} L 360 ${arcBottom + 14} L 382 ${arcBottom + 52}`}
        fill="none"
        stroke={colors.red}
        strokeWidth={5}
        strokeLinecap="round"
        opacity={head}
      />
      <text
        x={660}
        y={arcBottom + 98}
        textAnchor="middle"
        fontFamily={fonts.mono}
        fontSize={24}
        letterSpacing={4}
        fill={colors.red}
        opacity={hot}
      >
        FORBIDDEN
      </text>

      {boxes.map((b, i) => (
        <Layer key={b.id} cx={b.cx} label={b.id} n={b.n} delay={i * 6} hot={b.id === "Infrastructure" ? hot : 0} />
      ))}
    </svg>
  );
};

const Layer: React.FC<{ cx: number; label: string; n: string; delay: number; hot: number }> = ({
  cx,
  label,
  n,
  delay,
  hot,
}) => {
  const enter = useEnter(delay);
  return (
    <g opacity={enter.opacity}>
      <rect x={cx - BOX_W / 2} y={Y - BOX_H / 2} width={BOX_W} height={BOX_H} fill={colors.sheet} />
      <rect x={cx - BOX_W / 2} y={Y - BOX_H / 2} width={BOX_W} height={BOX_H} fill="url(#hatch)" opacity={0.6} />
      <rect
        x={cx - BOX_W / 2}
        y={Y - BOX_H / 2}
        width={BOX_W}
        height={BOX_H}
        fill="none"
        stroke={hot > 0 ? colors.red : colors.ink}
        strokeWidth={3}
      />
      <text
        x={cx - BOX_W / 2 + 18}
        y={Y - BOX_H / 2 + 34}
        fontFamily={fonts.mono}
        fontSize={20}
        letterSpacing={3}
        fill={colors.graphite}
      >
        LAYER {n}
      </text>
      <rect x={cx - 150} y={Y - 14} width={300} height={62} fill={colors.sheet} />
      <text x={cx} y={Y + 38} textAnchor="middle" fontFamily={fonts.serif} fontSize={56} fill={colors.ink}>
        {label}
      </text>
    </g>
  );
};
