# Animal art

Original vector art drawn for this project; no external fonts, libraries, raster textures, or remote image requests.

`public/art/{goat,penguin,rabbit,giraffe}.svg` are transparent 160 × 160 sprites. Feet sit near y=148; center ground contact near x=80. Draw a separate ground shadow and team ring so they remain upright during dash/rotation animations.

`public/art/{animal}-ultimate.svg` are self-contained 600 × 300 cut-in panels. Each embeds its own character paths so SVG-as-image restrictions do not cause missing artwork. Overlay localized skill text in the game UI. Preload only both selected animals and their cut-ins before a match.

Palette: cream goat with brown horns; navy penguin and orange beak; ivory rabbit with pink ears and mint scarf; gold giraffe with brown spots. Ultimate panels use warm violet/flames, ice blue/crystals, pink/speed streaks, and amber/spin trails respectively.

SVG XML validity checked with .NET XML parsing. No raster rendering verification was performed in the asset task.
