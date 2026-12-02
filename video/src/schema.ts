import { z } from "zod";

/** Editable copy for the promo; surfaced in the Remotion Studio props panel. */
export const promoSchema = z.object({
  version: z.string(),
  docsUrl: z.string(),
  scanCommand: z.string(),
  tagline: z.string(),
});

export type PromoProps = z.infer<typeof promoSchema>;

export const defaultProps: PromoProps = {
  version: "0.5.0",
  docsUrl: "kbourzayq.github.io/arch-guard",
  scanCommand:
    "archguard scan Shop.slnx --policy architecture.guardian.yaml --configuration Release --trusted",
  tagline: "Define your architectural boundaries once. Enforce them everywhere.",
};
