"""playersounds.py : what each of the player's own sound events is made of, with the curves that follow speed and impact"""
import sys,struct,json; sys.path.insert(0,'F:/ODMapKit/tools'); import bank
R={bank.fnv(n):n for n in('RTPC_HandImpactImpulse','RTPC_HandSpeed_RelToPlayer','RTPC_HandSpeed_RelToWorld','RTPC_HeadCollisionImpactSpeed','RTPC_LowerBodyImpactForce','RTPC_PlayerSpeed','RTPC_Player_SlideRecharge_Pitch','RTPC_Player_IsCarving','RTPC_Player_CarvingTurnForce','RTPC_Grip_Broken_Type','RTPC_ThrustersEmpty','RTPC_SoundEffectsVolume')}
P={0:'volume',2:'pitch',3:'lowpass',4:'highpass',5:'busvolume',6:'makeup'}
def curves(d):
    out=[]
    for p in range(len(d)-16):
        r=struct.unpack_from('<I',d,p)[0]
        if r not in R: continue
        typ,acc,par=d[p+4],d[p+5],d[p+6]; sc=d[p+11]; n=struct.unpack_from('<H',d,p+12)[0]
        if 0<n<40 and p+14+12*n<=len(d): out.append(dict(rtpc=R[r],param=P.get(par,par),scale=sc,points=[tuple(round(v,3) if i<2 else v for i,v in enumerate(struct.unpack_from('<ffI',d,p+14+12*k))) for k in range(n)]))
        else: out.append(dict(rtpc=R[r],raw=d[p:p+30].hex()))
    return out
W={'RTPC_PlayerSpeed':'speed','RTPC_HandImpactImpulse':'impulse','RTPC_HandSpeed_RelToPlayer':'reach','RTPC_LowerBodyImpactForce':'body','RTPC_HeadCollisionImpactSpeed':'head'}
# which recording plays at which speed or impact: the thresholds in the game's own sound settings (Init.bnk)
S={'Play_PlayerPaddle_Attack':(1720932701,'impulse',[0,255,531.4,820.8]),'Play_PlayerPaddle_Release':(3208944524,'reach',[0,395.4,656.4,890.7]),'Play_Player_HandSlide':(3435922629,'speed',[0,350,750]),'Play_Player_BodySlide':(4021159198,'speed',[0,1065]),
 'Play_PlayerIonThrustRelease':None,'Play_Player_IonThrust_Loop':None,'Play_Player_HeadCollide':None,'Play_Player_BodyCollide':None,'Play_PlayerGrabGeo':None,'Play_Player_Slide_Brake':None,'Play_UI_GripBroken':None,'Play_Player_Conveyor_Rail_Loop':None,'Play_Player_HandSlide_Rail':None}
V={1720932701:[4081349110,2637459620,4221645914,908978471],3208944524:[2810081021,3251595033,871544775,1755697744],3435922629:[1651821467,496201510,1710649602],4021159198:[4048056698,3391043499]}
def layers(e,sw):
    ver,H=bank.load(e); N={i:(k,d) for k,i,d in H}; out=[]
    def parent(i):
        k,d=N[i]; p=14 if k==2 else 0
        try:
            fx=d[p+1]; p+=2; p+=(1+7*fx) if fx else 0; p+=1; m=d[p]; p+=1+6*m; p+=4; q=struct.unpack_from('<I',d,p)[0]; return q if q in N else None
        except (IndexError,struct.error): return None
    for l in bank.plan(e,sw)[0]:
        if not l: continue
        src=[i for k,i,d in H if k==2 and str(struct.unpack_from('<I',d,5)[0])==l[0]['wav']]; ch=[]; i=src[0] if src else None
        while i is not None and i not in ch: ch.append(i); i=parent(i)
        cs=[]
        for i in ch:
            for c in curves(N[i][1]):
                if 'points' not in c or c['rtpc'] not in W: continue
                if c['param']=='volume' and c['scale']==2: what=0
                elif c['param']==1: what=1     # cents
                else: continue
                cs.append(dict(by=W[c['rtpc']],what=what,x=[q[0] for q in c['points']],y=[q[1] for q in c['points']]))
        db=-29. if e=='Play_Player_IonThrust_Loop' else l[0]['db']; out.append(dict(wavs=[a['wav'] for a in l],db=db,cents=l[0]['cents'],curves=cs))
    return out
if __name__=='__main__' and len(sys.argv)>1:
    for e in sys.argv[1:]: print(e,json.dumps(layers(e,{}))[:900])
elif __name__=='__main__':
    import os,glob,subprocess,shutil; R_='F:/ODMapKit/raw/'; A='F:/ODMapKit/Station/Assets/Station/Sound/'; out=[]; used=set()
    for e,s in S.items():
        st=[layers(e,{s[0]:v}) for v in V[s[0]]] if s else [layers(e,{})]; m=json.load(open(R_+f'audio/{e}.json',encoding='utf-8'))[0]
        out.append(dict(key=e,by=s[1] if s else '',at=s[2] if s else [0],far=((m.get('Properties') or {}).get('MaxAttenuationRadius') or m.get('MaxAttenuationRadius') or 5000)/100,states=[dict(layers=x) for x in st])); used|={w for x in st for l in x for w in l['wavs']}
        print(e,[[(len(l['wavs']),l['db'],l['cents'],len(l['curves'])) for l in x] for x in st])
    c=next(x for x in out if x['key']=='Play_Player_Conveyor_Rail_Loop'); l=c['states'][0]['layers']; out.append(dict(c,key='Play_Player_Conveyor_Rail_Start',states=[dict(layers=l[:1])])); c['states']=[dict(layers=l[1:])]   # the first voice is the start (Player_Conveyer_Start1-4) and does not go round
    hap=[]
    for n in 'Alert CoreOnTouch CoreOnTouchPing ForceRelease Generic Grab Grind Heartbeat'.split():
        k=json.load(open(R_+f'bp/Haptic_{n}.json',encoding='utf-8'))[0]['Properties']['HapticDetails']['Amplitude']; k=(k.get('EditorCurveData') or k)['Keys']; hap.append(dict(name=n,t=[max(0,round(q['Time'],4)) for q in k],v=[round(q['Value'],4) for q in k]))
    for n in 'Grenade_Throw Grenade_Impulse_Explosion Haptic_KeyRelease1 Tether_PullOut LightSwitch3'.split():
        c=json.loads(bytes(json.load(open(R_+f'bp/{n}.json',encoding='utf-8'))[0]['Properties']['ClipData']).decode('utf-8').rstrip(chr(0))); a=c['signals']['continuous']['envelopes']['amplitude']; hap.append(dict(name=n,t=[round(q['time'],4) for q in a],v=[round(max(q['amplitude'],(q.get('emphasis') or {}).get('amplitude',0)),4) for q in a])); print(n,len(a),'points',round(a[-1]['time'],2),'s, peak',max(hap[-1]['v']))
    for i in used:
        if os.path.exists(A+i+'.ogg') or os.path.exists(A+i+'.wav'): continue
        o=R_+f'audio/wav/{i}.wav'
        if not os.path.exists(o): subprocess.run(['F:/ODMapKit/tools/vgmstream/vgmstream-cli.exe','-i','-o',o,R_+f'audio/wem/{i}.wem'],capture_output=True)
        if os.path.exists(o): shutil.copy(o,A+i+'.wav')
        else: print('NOT CONVERTED',i)
    json.dump(dict(sounds=out,feels=hap),open('F:/ODMapKit/Station/Data/player.json','w')); print(len(out),'sounds',len(used),'files',len(hap),'vibrations')
