import React from "react";
import { Composition } from "remotion";
import { ArchGuardPromo } from "./ArchGuardPromo";
import { defaultProps, promoSchema } from "./schema";
import { TOTAL_FRAMES } from "./theme";

export const RemotionRoot: React.FC = () => (
  <Composition
    id="ArchGuardPromo"
    component={ArchGuardPromo}
    schema={promoSchema}
    defaultProps={defaultProps}
    durationInFrames={TOTAL_FRAMES}
    fps={30}
    width={1920}
    height={1080}
  />
);
