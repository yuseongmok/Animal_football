from pathlib import Path
from PIL import Image
from fontTools import subset
root=Path(__file__).resolve().parent
source=root.parent/'Design/Landing/hero-v1'
(root/'images').mkdir(exist_ok=True)
(root/'fonts').mkdir(exist_ok=True)
for name,out,size in [('hero-background','stadium',1672),('hero-left','animals-left',800),('hero-right','animals-right',800),('hero-ball','ball',360)]:
    im=Image.open(source/(name+'.png'))
    im.thumbnail((size,size))
    im.save(root/'images'/(out+'.webp'),quality=88,method=6)
options=subset.Options(); options.flavor='woff2'
font=subset.load_font(str(root.parent/'Assets/AnimalFootball/Fonts/WildKickKR.ttf'),options)
subsetter=subset.Subsetter(options=options)
subsetter.populate(text=(root/'index.html').read_text(encoding='utf-8'))
subsetter.subset(font)
subset.save_font(font,str(root/'fonts/wild-kick.woff2'),options)
import shutil
shutil.copy(root.parent/'Assets/AnimalFootball/Fonts/OFL.txt',root/'fonts/OFL.txt')
for p in root.rglob('*'):
    if p.is_file(): print(p.relative_to(root),p.stat().st_size)
