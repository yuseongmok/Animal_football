"""Split our original vector artwork into articulated Unity sprite layers."""
from pathlib import Path
import xml.etree.ElementTree as ET
import json

root = Path(__file__).resolve().parents[1]
out = root / 'Tools' / 'UnityVectors'
out.mkdir(exist_ok=True)
ET.register_namespace('', 'http://www.w3.org/2000/svg')
manifest = []

def save(animal, part, markup, pivot, stroke='#30251e'):
    svg = f'<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 160 160"><g stroke="{stroke}" stroke-width="3.5" stroke-linecap="round" stroke-linejoin="round">{markup}</g></svg>'
    filename = f'{animal}_{part}'
    (out / (filename + '.svg')).write_text(svg, encoding='utf-8')
    manifest.append(dict(name=filename, animal=animal, part=part, pivot=[pivot[0]/160,1-pivot[1]/160], anchor=pivot))

def source(animal):
    g = ET.parse(root / f'web/public/art/{animal}.svg').getroot().find('{http://www.w3.org/2000/svg}g')
    return [ET.tostring(c, encoding='unicode') for c in g]

g = source('goat')
save('goat','Body',g[0]+'<path fill="#fff7e9" d="M31 105Q31 87 57 91L91 91Q109 93 109 110Q109 126 87 126H51Q30 126 31 105Z"/><path fill="#e9dac2" stroke="none" d="M35 112q35 16 69-2q0 15-26 15H53q-17 0-18-13"/>',(72,108))
save('goat','Head',''.join(g[4:-1]),(91,104))
for name,x,y in [('BackLeg',46,119),('FarLeg',91,119),('LeftFoot',58,121),('RightFoot',101,121)]:
    save('goat',name,f'<path fill="{ "#ddc8a7" if name in ["BackLeg","FarLeg"] else "#fff5e4"}" d="M{x-5} {y-3}v23q0 8 7 7q6 0 6-8v-22Z"/><path fill="#775844" d="M{x-5} {y+20}h13v5q-6 5-13-1Z"/>',(x+1,y))

p = source('penguin')
save('penguin','Body',''.join(p[2:]),(80,110),'#192733')
save('penguin','LeftArm','<path fill="#29394c" d="M49 79Q37 84 26 104Q23 113 34 111L49 105Z"/>',(48,80),'#192733')
save('penguin','RightArm','<path fill="#29394c" d="M111 79q14 8 25 26q5 9-4 10l-20-8Z"/>',(112,80),'#192733')
for name,x in [('LeftFoot',55),('RightFoot',104)]:
    save('penguin',name,f'<path fill="#f8af32" d="M{x-4} 132q-18 9-12 15q13 4 26-7l-2-9Z"/>',(x,134),'#192733')

r = source('rabbit')
save('rabbit','Body',r[0]+'<ellipse fill="#fff9f4" cx="81" cy="122" rx="27" ry="20"/><ellipse fill="#fff" stroke="none" cx="81" cy="119" rx="17" ry="15"/>'+''.join(r[19:]),(80,120),'#40303a')
save('rabbit','Head',''.join(r[4:19]),(81,108),'#40303a')
for name,x in [('LeftFoot',58),('RightFoot',103)]:
    save('rabbit',name,f'<path fill="#fff9f4" d="M{x-5} 130q-17 6-15 13q9 10 28-1l1-11Z"/><ellipse fill="#efc1ce" stroke="none" cx="{x-5}" cy="142" rx="7" ry="2"/>',(x,132),'#40303a')
for name,x in [('LeftArm',56),('RightArm',105)]:
    save('rabbit',name,f'<ellipse fill="#fff9f4" cx="{x}" cy="119" rx="6" ry="10"/>',(x,113),'#40303a')

g = source('giraffe')
save('giraffe','Body',''.join(g[:2])+'<path fill="#f6cb71" d="M34 108q1-17 28-14l33 3q20 7 18 21q-1 12-26 10H53q-22-2-19-20Z"/><path fill="#ad7343" stroke="none" d="m43 100 10-1 4 9-8 8-12-4m23 5 11-3 8 9-6 11-12-2m31-18 12 1 3 10-11 4-7-8"/>',(72,110),'#513626')
save('giraffe','Neck','<path fill="#f6cb71" d="M76 113 77 52 100 52 107 116Z"/><path fill="#ad7343" stroke="none" d="m80 63 14-3 5 10-12 7-8-6m2 20 14-3 6 12-12 6-8-7"/>'+g[5],(90,108),'#513626')
save('giraffe','Head',''.join(g[6:-1]),(96,70),'#513626')
for name,x in [('BackLeg',48),('FarLeg',96),('LeftFoot',59),('RightFoot',107)]:
    save('giraffe',name,f'<path fill="#f5c875" d="M{x-5} 120v22q1 8 7 5q5-1 5-7v-20Z"/><path fill="#93623d" d="M{x-5} 139h12v5q-6 6-12 0Z"/>',(x,122),'#513626')

(out/'manifest.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
print(f'Prepared {len(manifest)} articulated sprite layers.')
