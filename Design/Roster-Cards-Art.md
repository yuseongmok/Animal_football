# Player roster cards

Built-in image generation, 2026-12-08. Saved as `Assets/AnimalFootball/Resources/Lobby/roster-cards-v1.png`. Original animal portraits are unchanged. Frame corners are preserved with nine slicing; names and descriptions are runtime text. Two badges distinguish ordinary and ultimate skills (not unique icons for each animal).

## Prompt

Production transparent sprite atlas for Wild Kick cute hand-illustrated animal football mobile game. Exactly 2 columns x 2 rows in 1536x1024 canvas, separate objects entirely within each cell, ample transparent padding. TOP LEFT: blank portrait player registration card, creamy parchment enamel center, slim warm brown edge, tiny teal stitched corner decoration, portrait 0.78 width to height, front facing, flat, no text or pictures, central 80 percent empty cream. TOP RIGHT: same exact size and shape player card but elegant golden selected border, same blank cream center, tiny small checkmark embossed at top right corner only. Both cards clean, restrained painted cel shading and softly rounded corners, fixed edge ornament for nine slicing, not fantasy ornate. BOTTOM LEFT: small circular teal and cream illustrated paw badge representing normal skill. BOTTOM RIGHT: circular gold and cream illustrated shooting star badge representing ultimate skill. Badges each centered in its own cell with large transparent padding. Match cozy cute animal football clubhouse, light painterly polish, delicate brown outlines, cream teal golden yellow palette. Absolutely no letters, words, watermark or background. Four isolated sprites, true alpha transparency.

transparent_background: true

## Verification

Unity runtime renders checked at 1400×760 and 844×390 landscape. Final user requirement: only owned animals appear. Tests cover 13 owned players reaching the last row, selecting Rudolph, two owned players with no scrollbar, and an empty collection. A narrow teal scrollbar replaces the distorted illustrated button; vertical mask softness fades cards at the viewport edges and the header has extra clearance. Reopening reveals the active owned player's row. Unowned animals remain discoverable in the existing shop. This is a mobile-sized render check, not physical-phone touch testing. Existing purchase-flow regression checks also passed.
