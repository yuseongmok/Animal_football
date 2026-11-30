from pathlib import Path
import sys
root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root / 'Tools/.python'))
from fontTools.ttLib import TTFont
from fontTools.varLib.instancer import instantiateVariableFont
from fontTools import subset

font = TTFont(root / 'Tools/NotoSansKR-source.ttf')
font = instantiateVariableFont(font, {'wght': 600}, inplace=True)
# Keep all Hangul syllables for player-created names; omit unused CJK ideographs.
chars = ''.join(chr(i) for i in range(32, 127)) + ''.join(chr(i) for i in range(0xAC00, 0xD7A4))
chars += ''.join(chr(i) for i in range(0x3130, 0x318F)) + '·…→!★'
for path in (root/'Assets/AnimalFootball').rglob('*.cs'):
    chars += path.read_text(encoding='utf-8')
options = subset.Options()
options.layout_features = ['kern']
subsetter = subset.Subsetter(options=options)
subsetter.populate(text=chars)
subsetter.subset(font)
# Rename the subset as required by OFL reserved-font-name terms.
for record in font['name'].names:
    if record.nameID in [1, 2, 3, 4, 6]:
        name = 'WildKickKR-Semibold' if record.nameID == 6 else 'Wild Kick KR'
        record.string = name.encode(record.getEncoding(), errors='replace')
dest = root/'Assets/AnimalFootball/Fonts/WildKickKR.ttf'
font.save(dest)
print(f'Subset font: {dest.stat().st_size:,} bytes')
