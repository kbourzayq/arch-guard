import React from "react";
import { AbsoluteFill, interpolate, useCurrentFrame } from "remotion";
import { BoundaryMap } from "../components/BoundaryMap";
import { Em, Heading } from "../components/Heading";
import { Paper } from "../components/Paper";
import { Tag } from "../components/Tag";
import { useEnter } from "../components/motion";

const VIOLATION_START = 70;

export const Problem: React.FC = () => {
  const frame = useCurrentFrame();
  const flip = interpolate(frame, [VIOLATION_START + 50, VIOLATION_START + 64], [0, 1], {
    extrapolateLeft: "clamp",
    extrapolateRight: "clamp",
  });
  const note = useEnter(VIOLATION_START + 56);

  return (
    <Paper plate={2}>
      <AbsoluteFill style={{ padding: "130px 150px 0" }}>
        <Heading eyebrow="The problem" index="00" size={118}>
          One <Em>reverse</Em> dependency
          <br />
          is all it takes.
        </Heading>
      </AbsoluteFill>

      <div style={{ position: "absolute", top: 430, left: 0 }}>
        <BoundaryMap violationStart={VIOLATION_START} />
      </div>

      <div style={{ position: "absolute", right: 170, bottom: 120 }}>
        <div style={{ opacity: 1 - flip, position: "absolute", right: 0 }}>
          <Tag tone="ink" size={30}>
            Build succeeded ✓
          </Tag>
        </div>
        <div style={{ opacity: Math.min(flip, note.opacity) }}>
          <Tag tone="stamp" size={30}>
            Compiles · architecture drifted
          </Tag>
        </div>
      </div>
    </Paper>
  );
};
