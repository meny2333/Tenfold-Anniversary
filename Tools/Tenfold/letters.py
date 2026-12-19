"""Bake the letterpress captions into a single transparent atlas, no runtime font dependency."""
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from pathlib import Path
lines=[('2016  /  寄出','给十年后的你'),('途中  /  第一页','还记得，第一次转弯吗？'),('2020  /  封存','那年冬天，信没能寄到。'),('2023.11.16  /  旅程','冰开了。我们继续走吧。'),('空邮  /  越过山谷','沿着白花，风会带路。'),('2026  /  青石巷','走过长巷，你也一直在这里。'),('十年一线  /  2016 — 2026','谢谢你，接住了这封信。')]
path='/usr/share/fonts/noto-cjk/'
small=ImageFont.truetype(path+'NotoSansCJK-Bold.ttc',32,index=2)
large=ImageFont.truetype(path+'NotoSerifCJK-Bold.ttc',57,index=2)
atlas=Image.new('RGBA',(1024,8*208))
for n,(stamp,phrase) in enumerate(lines):
    tile=Image.new('RGBA',(1024,208)); pen=ImageDraw.Draw(tile)
    pen.text((50,48),stamp,font=small,fill='#ffe5a0',anchor='lm')
    pen.line((51,86,127,86),fill='#f06450',width=7)
    pen.text((47,137),phrase,font=large,fill='#fff9ea',anchor='lm')
    shadow=Image.new('RGBA',tile.size,'#1a1338'); shadow.putalpha(tile.getchannel('A').filter(ImageFilter.MaxFilter(9)).filter(ImageFilter.GaussianBlur(7)).point(lambda x:min(240,x*1.75)))
    atlas.alpha_composite(shadow,(1,208*n+4));atlas.alpha_composite(tile,(0,208*n))
atlas.save(Path('Assets/Levels/Tenfold/Postmarks.png'))
print("Saved Assets/Levels/Tenfold/Postmarks.png")
