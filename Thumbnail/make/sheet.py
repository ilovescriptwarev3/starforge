from PIL import Image
S='E:/claude-tmp/claude/s/870836600218/scratchpad/'; o=Image.new('RGB',(2000,420),(60,60,80))
for i in range(5): a=Image.open(f'{S}t{i+1}.png').resize((400,400)); o.paste(a,(i*400,10),a)
o.save(S+'t.png')
