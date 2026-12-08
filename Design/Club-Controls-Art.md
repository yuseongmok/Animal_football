# Club controls v3

Generated with built-in image generation, 2026-12-08. Runtime text remains separate from artwork. Asset: `Assets/AnimalFootball/Resources/Lobby/club-controls-v3.png`.

Four sprites: gold primary button, cream secondary button, cream product panel, gold-corner checkout panel. Unity slices preserve corners; only the middle stretches. Shop cards and checkout use this skin; other windows are separate follow-up work.

## Generation prompt

Create ONE production UI skin sprite sheet for Wild Kick, cute animal football clubhouse game. Landscape 1536x1024 canvas, exactly TWO columns and TWO rows, each asset wholly isolated in its equal cell with transparent gaps. Top LEFT: blank golden yellow primary action button, horizontal rounded rectangle, shallow illustrated bevel and golden bottom lip, warm brown thin outline. Top RIGHT: matching blank warm cream secondary button with slim tan bottom lip. Bottom LEFT: blank cream paper/enamel product card panel, softly rounded corners, light warm brown fine edge and very subtle bottom shadow, no studs. Bottom RIGHT: matching slightly more substantial cream dialog panel with tasteful tiny gold corner accents. All FOUR are FRONT FACING, perfectly horizontal, no perspective tilt; button aspect ratio 3.3:1, panel aspect ratio 1.8:1. Absolutely no text, lettering, icons, badges, crests or logos. Corners and all ornament restricted to narrow edges so these sprites can be NINE-SLICED in Unity: large central area flat uniform cream or gold; no gradient across central area; only edge lighting and modest handmade paint detail at corners. Match cozy hand illustrated cream/teal/gold animal football aesthetic, polished mobile casual game, restrained warm cel shading, clean tasteful silhouette, NOT thick black outlines, NOT photorealistic, NOT rough wooden planks, NOT decorative fantasy filigree. True transparent alpha outside shapes, no background or divider lines. Keep all four silhouettes separate with at least 30 pixels padding from cell edges.

transparent_background: true

## Validation

Unity PaymentValidation passed at 1400×760 and 844×390 landscape render sizes. Checked coin and package cards, purchase confirmation, reward, nickname edit, folded/expanded test options, and local HTTP reward grants. Dialog transitions clear transient particles and hide test controls during submission. This is rendered mobile-size validation, not a physical-phone keyboard or touch test.
