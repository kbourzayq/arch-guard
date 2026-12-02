import React from "react";
import { AbsoluteFill } from "remotion";
import { linearTiming, TransitionSeries } from "@remotion/transitions";
import { fade } from "@remotion/transitions/fade";
import { slide } from "@remotion/transitions/slide";
import { Cta } from "./scenes/Cta";
import { Hook } from "./scenes/Hook";
import { Policy } from "./scenes/Policy";
import { Problem } from "./scenes/Problem";
import { RulePacks } from "./scenes/RulePacks";
import { Scan } from "./scenes/Scan";
import { Surfaces } from "./scenes/Surfaces";
import type { PromoProps } from "./schema";
import { colors, sceneFrames, TRANSITION_FRAMES } from "./theme";

const timing = linearTiming({ durationInFrames: TRANSITION_FRAMES });

/** ~47s developer promo: hook → problem → policy → scan → surfaces → rule packs → CTA. */
export const ArchGuardPromo: React.FC<PromoProps> = ({ version, docsUrl, scanCommand, tagline }) => (
  <AbsoluteFill style={{ background: colors.paper }}>
    <TransitionSeries>
      <TransitionSeries.Sequence durationInFrames={sceneFrames.hook}>
        <Hook />
      </TransitionSeries.Sequence>
      <TransitionSeries.Transition presentation={fade()} timing={timing} />
      <TransitionSeries.Sequence durationInFrames={sceneFrames.problem}>
        <Problem />
      </TransitionSeries.Sequence>
      <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing} />
      <TransitionSeries.Sequence durationInFrames={sceneFrames.policy}>
        <Policy />
      </TransitionSeries.Sequence>
      <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing} />
      <TransitionSeries.Sequence durationInFrames={sceneFrames.scan}>
        <Scan scanCommand={scanCommand} />
      </TransitionSeries.Sequence>
      <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing} />
      <TransitionSeries.Sequence durationInFrames={sceneFrames.surfaces}>
        <Surfaces />
      </TransitionSeries.Sequence>
      <TransitionSeries.Transition presentation={slide({ direction: "from-right" })} timing={timing} />
      <TransitionSeries.Sequence durationInFrames={sceneFrames.rulePacks}>
        <RulePacks />
      </TransitionSeries.Sequence>
      <TransitionSeries.Transition presentation={fade()} timing={timing} />
      <TransitionSeries.Sequence durationInFrames={sceneFrames.cta}>
        <Cta version={version} docsUrl={docsUrl} tagline={tagline} />
      </TransitionSeries.Sequence>
    </TransitionSeries>
  </AbsoluteFill>
);
