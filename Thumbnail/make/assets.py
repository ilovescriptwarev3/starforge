"""assets.py : packs the pictures and letters into the page itself (page.html -> Thumbnail Maker.html). They have to be inside the page's own files, otherwise a browser does not let a page on your disk save the picture it made."""
import base64,io,glob,os; from PIL import Image
R='F:/ODMapKit/'; out=[]
def add(name,group,im,cut):
    b=io.BytesIO(); im.save(b,'WEBP',quality=92 if cut else 88,method=4); t=im.copy(); t.thumbnail((180,180)); c=io.BytesIO(); t.save(c,'WEBP',quality=80); e=lambda x:'data:image/webp;base64,'+base64.b64encode(x.getvalue()).decode(); out.append(f'{{name:{name!r},group:{group!r},w:{im.width},h:{im.height},src:"{e(b)}",thumb:"{e(c)}"}}')
nice=dict(stand='Standing',point='Pointing',catch='Reaching',wave='Waving',fly='Flying')
for f in sorted(glob.glob(R+'Thumbnail/drifter/*.png'),key=lambda f:('_' in os.path.basename(f),f)):
    a=Image.open(f).convert('RGBA'); a=a.crop(a.getchannel('A').getbbox()); p=os.path.basename(f)[:-4].split('_'); add(nice[p[0]]+(' ('+p[1]+')' if len(p)>1 else ''),'Drifter',a,True)
for n,f in(('Station in space','spectator/4_Overview'),('Driftball arena','spectator/4_Prime_Overview'),('Entrance','spectator/4_Main_Entrance'),('Shuttle','game/1_shuttle'),('Sideline','spectator/3_sideline'),('Lounge','spectator/2_AA_Zac_orbit')): add(n,'Backgrounds',Image.open(R+f'pictures/{f}.png').convert('RGB'),False)
add('IAA badge','Extras',Image.open(R+'Station/Assets/Station/UI/Logo_Default.png').convert('RGBA'),True)
F=''.join(f'@font-face{{font-family:"{n}";src:url(data:font/otf;base64,{base64.b64encode(open(R+"Station/Assets/Station/UI/"+f+".otf","rb").read()).decode()})}}' for n,f in(('Magistral Bold','MagistralBold'),('Magistral','MagistralMedium')))
js='window.ASSETS=['+',\n'.join(out)+'];'
page=open(R+'Thumbnail/make/page.html',encoding='utf-8').read(); assert page.count('<script src="assets.js"></script>')==1
page=page.replace('</head>','<style>'+F+'</style></head>',1).replace('<script src="assets.js"></script>','<script>'+js+'</script>'); o=R+'Thumbnail/Thumbnail Maker.html'; open(o,'w',encoding='utf-8').write(page); print(len(out),'pictures',os.path.getsize(o)>>10,'KB')
