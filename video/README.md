# Architecture Guardian promo video

A ~47 second, 1920x1080, 30 fps developer promo built with [Remotion](https://www.remotion.dev).
It is independent from the .NET solution and CI; nothing here is part of the shipped packages.

Scenes: hook → problem → policy → scan → surfaces → rule packs → call to action.
Visual direction: a printed architectural drawing. Warm paper, black ink and a single
red-pencil colour that only ever marks what is wrong; Instrument Serif for headlines, DM Mono
for code and labels; hairline rules, plate numbers and a rubber stamp instead of UI chrome.
Palette and fonts live in `src/theme.ts`. `public/logo.svg` is the docs-site mark
(`website/src/assets/logo.svg`) recoloured in ink and paper to suit the print look.

```sh
npm install
npm run dev      # open Remotion Studio and preview "ArchGuardPromo"
npm run render   # writes out/arch-guard-promo.mp4 (gitignored)
npm run lint     # eslint + tsc
```

The version, docs URL, scan command and tagline are props (`src/schema.ts`), editable in
the Studio side panel. Scene lengths live in `src/theme.ts`. Update the version prop and
copy when a release changes the install command or feature claims.
