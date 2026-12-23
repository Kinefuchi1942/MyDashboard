# starry-card.html を画像にして、カード部分だけを並べた比較画像（左＝夜、右＝昼）も作る
import os, subprocess, tempfile
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__))
EDGE = r'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
prof = tempfile.mkdtemp()
for v in 'ABC':
    for s, q in (('', ''), ('-day', '&day=1')):
        subprocess.run([EDGE, '--headless', '--disable-gpu', '--hide-scrollbars', '--window-size=1920,1080',
                        '--user-data-dir=' + prof, '--screenshot=' + os.path.join(HERE, f'starry-{v}{s}.png'),
                        'file:///' + HERE.replace('\\', '/') + f'/starry-card.html?v={v}{q}'],
                       check=True, capture_output=True, timeout=60)
f = ImageFont.truetype('C:/Windows/Fonts/YuGothB.ttc', 24)
N = {'A': 'A　時間ごとの条件（今の天気カードと同じ形）', 'B': 'B　今夜のタイムライン（月・惑星が見える時間）', 'C': 'C　いまの南の空（星図）'}
o = Image.new('RGB', (1800, 1056), '#0b0d14')
d = ImageDraw.Draw(o)
for i, v in enumerate('ABC'):
    d.text((20, 14 + i * 350), N[v], font=f, fill='#F4F7FB')
    for j, s in enumerate(('', '-day')):
        o.paste(Image.open(os.path.join(HERE, f'starry-{v}{s}.png')).convert('RGB').crop((84, 414, 968, 716)), (12 + j * 892, 46 + i * 350))
o.save(os.path.join(HERE, 'starry-compare.png'))
