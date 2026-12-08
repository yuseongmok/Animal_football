# Mailbox and recruitment artwork

Built-in image generation, 2026-12-08. Assets: `Assets/AnimalFootball/Resources/Lobby/mail-gifts-v1.png` and `recruit-stage-v1.png`. Text, account rewards, buttons, and animation remain separate runtime UI. Existing animals and the painted capsule remain unchanged.

## Mail prompt

One production transparent sprite atlas for Wild Kick, cozy cute animal football clubhouse game. 1536x1024, exactly 2 columns and 2 rows, four separate centered objects with ample transparent margins. TOP LEFT closed cream paper envelope with gold edging and small teal wax seal embossed with cute paw. TOP RIGHT same envelope open with blank cream letter protruding and a little warm gold sparkle, match exact scale and perspective as closed envelope. BOTTOM LEFT small empty wooden mail tray with teal cloth, a single decorative leaf, friendly quiet empty inbox illustration. BOTTOM RIGHT small round teal wax seal with golden checkmark for received mail. Restrained hand-painted cel shading, slim warm brown outline, cream teal and golden yellow palette, cozy polished casual mobile game icon art. Clean silhouettes, no black heavy borders, no photorealism, no words or letters, no characters, no background, no contact sheet lines, true transparent alpha outside all four objects. Each object occupies about 70 percent of its own cell; top envelopes have a 1.3:1 aspect ratio.

## Recruitment prompt

Production sprite sheet with two separate hand-painted UI props for Wild Kick cute animal football club, true transparent background. Landscape 1536x1024. TOP HALF: one elegant oval low presentation podium, cream stone top with subtle teal football pitch line motif, teal enamel side band, slim gold edging, warm brown delicate outline, wide 4:1 silhouette, front viewed slightly from above, generous transparent padding. No tall columns, no background, no glow halo. BOTTOM HALF: one blank long cream championship ribbon edged with gold and small teal folded tails, tiny football-and-leaf crest at its left end; central text area EMPTY, wide 5:1 aspect ratio; frontal horizontal, restrained hand-painted cel shading. Cozy polished mobile casual game, cream teal golden yellow, match adorable animal sports illustrations, no writing, no letters, no words. Keep each object fully isolated within its own half and all edges visible. Not photorealistic, not primitive geometric placeholder, not ornate fantasy.

Both calls used transparent_background: true. Alpha is preserved; runtime sprites are sliced without painting over generated assets.

## Scope and validation

Mailbox: shared illustrated panels/buttons, envelope and received seal, painted draw ticket, empty tray, soft list boundaries, hidden scrollbar for a short list, dimmed gift receipt with opening envelope/ticket lift and explicit dismissal. Reward grants remain server-controlled.

Recruitment: illustrated podium and ribbon, shared result panel/buttons; existing capsule split, animal jump, pose, reveal timing and server draw rules remain intact.

Lobby: shared cream controls, illustrated coin, profile/wallet panels, and extra-menu panel. Main illustrated matchmaking flag and gold play button are preserved.

Validation uses Unity renders at PC and mobile landscape dimensions with isolated localhost account storage. It checks real mail claiming, duplicate-claim guard, eight-row scrolling, empty mailbox and the mail-ticket-to-draw flow. Firebase is mocked in this local fixture; no real user reward is claimed for testing. Physical-device touch testing remains outstanding.

Final runtime import size is 512 pixels for each new atlas (original PNGs preserved). Forced reimport and texture-width assertions verify this actually applies. Compressed Unity data decreased from 18,616,154 bytes in the initial UI build to 17,141,756 bytes; the previous deployed roster build was 16,536,234 bytes. Thus this UI work adds about 0.61 MB to the data download after sizing, rather than about 2.08 MB before sizing. This is a byte-size comparison, not a measured mobile loading-time result.
