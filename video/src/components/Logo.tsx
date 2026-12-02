import React from "react";
import { Img, staticFile } from "remotion";

/** Arch Guard mark (copied from website/src/assets/logo.svg). */
export const Logo: React.FC<{ size?: number }> = ({ size = 120 }) => (
  <Img src={staticFile("logo.svg")} style={{ width: size, height: size }} />
);
