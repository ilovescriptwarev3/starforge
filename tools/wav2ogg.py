"""wav2ogg.py : wav -> ogg in short blocks (the encoder overflows its stack on long music in one go)"""
import soundfile,glob,os
w=glob.glob('F:/ODMapKit/Station/Assets/Station/Sound/*.wav'); n=0
for x in w:
    with soundfile.SoundFile(x) as i:
        with soundfile.SoundFile(x[:-4]+'.ogg','w',i.samplerate,i.channels,format='OGG',subtype='VORBIS') as o:
            for b in i.blocks(8192): o.write(b)
        N=i.frames
    if soundfile.info(x[:-4]+'.ogg').frames==N: os.remove(x); n+=1
    else: print('length differs',x)
print('converted',n,'of',len(w))
