import React from "react";
import { interpolate, useCurrentFrame, useVideoConfig } from "remotion";
import { colors } from "../theme";

type Props = {
  text: string;
  /** Scene frame at which typing starts. */
  start?: number;
  charsPerSecond?: number;
  cursor?: boolean;
};

/** Frame-driven typewriter; the cursor blinks and stays after the last character. */
export const TypeWriter: React.FC<Props> = ({ text, start = 0, charsPerSecond = 40, cursor = true }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const typed = Math.max(0, Math.floor(((frame - start) / fps) * charsPerSecond));
  const visible = text.slice(0, typed);
  const done = typed >= text.length;
  const blink = interpolate(frame % 30, [0, 14, 15, 29], [1, 1, 0, 0]);

  return (
    <>
      {visible}
      {cursor && frame >= start ? (
        <span style={{ opacity: done ? blink : 1, color: colors.red }}>▌</span>
      ) : null}
    </>
  );
};

/** Frames needed to type `length` characters at the given speed. */
export const typingFrames = (length: number, charsPerSecond: number, fps = 30) =>
  Math.ceil((length / charsPerSecond) * fps);
