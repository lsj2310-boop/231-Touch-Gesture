from PIL import Image, ImageDraw
S=1024
im=Image.new("RGBA",(S,S),(0,0,0,0)); d=ImageDraw.Draw(im)
d.rounded_rectangle((40,120,984,904),150,fill=(43,51,60,255))
for i in range(3):
    x=512+(i-1)*230
    d.rounded_rectangle((x-34,250,x+34,640),34,fill=(150,117,68,255))
    d.ellipse((x-88,560,x+88,736),fill=(255,183,77,255))
im.resize((256,256),Image.LANCZOS).save("build/icon.png")
im.save("build/icon.ico",sizes=[(s,s) for s in (16,20,24,32,40,48,64,256)])
