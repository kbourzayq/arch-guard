import { loadFont as loadSerif } from "@remotion/google-fonts/InstrumentSerif";
import { loadFont as loadMono } from "@remotion/google-fonts/DMMono";

// A printed-drawing palette: warm paper, black ink, one red-pencil colour for what is wrong.
export const colors = {
  paper: "#ece6d8",
  paperDeep: "#e2dac7",
  sheet: "#f4efe3",
  ink: "#17150f",
  graphite: "#6b6559",
  rule: "rgba(23,21,15,0.28)",
  red: "#d23a1f",
} as const;

const serif = loadSerif("normal", { weights: ["400"], subsets: ["latin"] });
const serifItalic = loadSerif("italic", { weights: ["400"], subsets: ["latin"] });
const mono = loadMono("normal", { weights: ["400", "500"], subsets: ["latin"] });

export const fonts = {
  serif: serif.fontFamily,
  serifItalic: serifItalic.fontFamily,
  mono: mono.fontFamily,
} as const;

/** Page margin used by the Paper frame; scene content lives inside it. */
export const MARGIN = 72;

/** Scene lengths in frames at 30fps; transitions overlap neighbouring scenes. */
export const TRANSITION_FRAMES = 10;
export const sceneFrames = {
  hook: 130,
  problem: 200,
  policy: 220,
  scan: 320,
  surfaces: 220,
  rulePacks: 170,
  cta: 210,
} as const;

export const SCENE_COUNT = Object.keys(sceneFrames).length;

export const TOTAL_FRAMES =
  Object.values(sceneFrames).reduce((sum, frames) => sum + frames, 0) -
  TRANSITION_FRAMES * (SCENE_COUNT - 1);
