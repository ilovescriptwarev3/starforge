"""ui.py : the game's menus (widget blueprints) -> Station/Assets/Station/Kiosk/ui.json (flat node lists) and their pictures"""
import json,os,re,sys
R='F:/ODMapKit/raw/bp/'; OUT=os.environ.get('UI_OUT','F:/ODMapKit/Station/Assets/Station/Kiosk/')
W='''WBP_SharedIAPKiosk WBP_SharedATMKiosk W_CommonButton_A2 WBP_Customization WBP_CustomizationCategory WBP_ItemThumbnail WBP_ItemThumbnailWithText WBP_SettingsAndSafety WBP_GameOptions WBP_PlayerReport WBP_ReportPlayerListEntry WBP_RadioButtons WBP_RadioButton WBP_ArenaSettings WBP_ReplayOptions WBP_CosmeticOptions WBP_PlayerAdmin WBP_AdminPlayerListEntry WBP_UniversalQuestKiosk WBP_UniversalLocationEntry
WBP_UniversalQuestLineSelectionEntry WBP_UniveralQuestEntry WBP_UniveralTaskEntry WBP_UniversalRewardEntry WBP_Roster WBP_Scraprun_RosterRunners WBP_DriftballMatchmakerWidget WBP_QuestBeacon WBP_ChallengeLeaderboard WBP_ChallengeLeaderboardEntry WBP_Scoreboard_Scraprun_Global WBP_StationBrowser WBP_StationBrowserFleetButton WBP_StationEntry WBP_MatchStartScreen WBP_Scraprun_MatchProgressBars'''.split()
pics=set(); mats=set(); kinds={}
en=lambda v,d: d if v is None else {'Fill':0,'Left':1,'Top':1,'Center':2,'Right':3,'Bottom':3}[str(v).split('_')[-1]]
def col(c,d=(1,1,1,1)):
    if not c: return list(d)
    c=c.get('SpecifiedColor',c) if isinstance(c,dict) else c; return [round(c.get(k,1),5) for k in 'RGBA'] if 'R' in c else list(d)
mg=lambda m,d=(0,0,0,0): [m.get(k,0) for k in('Left','Top','Right','Bottom')] if m else list(d)
xy=lambda v,d: [v.get('X',d),v.get('Y',d)] if v else [d,d]
def res(b):
    o=(b or {}).get('ResourceObject')
    if not o: return ''
    n=o['ObjectName'].split("'")[1]; (pics if 'Texture' in o['ObjectName'].split("'")[0] else mats).add((n,o['ObjectPath'].rsplit('.',1)[0])); return n
def brush(b,n,pre,size=32):
    b=b or {}; n[pre+'pic']=res(b); n[pre+'tint']=col(b.get('TintColor')); n[pre+'size']=xy(b.get('ImageSize'),size); n[pre+'none']='NoDrawType' in str(b.get('DrawAs',''))
def conv(w):
    D=json.load(open(R+w+'.json',encoding='utf-8')); idx=lambda o:int(o['ObjectPath'].rsplit('.',1)[1]) if o and o.get('ObjectPath','').startswith('/Game') and w in o['ObjectPath'] else None; N=[]
    def go(i,par,slot,ps):
        x=D[i]; p=x.get('Properties') or {}; t=x['Type']; kinds[t]=kinds.get(t,0)+1; n=dict(type=t,name=x['Name'],parent=par); me=len(N); N.append(n); st=slot.get('Properties') or {} if slot else {}; T=slot['Type'] if slot else ''
        # Slate's own defaults per kind of slot
        dh,dv=(1,1) if 'Overlay' in T else (2,2) if 'Button' in T or 'ScaleBox' in T else (0,0); n['h']=en(st.get('HorizontalAlignment'),dh); n['v']=en(st.get('VerticalAlignment'),dv); n['pad']=mg(st.get('Padding'),(4,2,4,2) if 'ButtonSlot' in T and 'Padding' not in st else (0,0,0,0)); z=st.get('Size') or {}; n['fill']=z.get('Value',1.) if 'Fill' in str(z.get('SizeRule','')) else 0; n['row']=st.get('Row',0); n['column']=st.get('Column',st.get('column',0))
        vis=str(p.get('Visibility','')).split('::')[-1]; n['vis']=2 if vis=='Collapsed' else 1 if vis=='Hidden' else 0; r=p.get('RenderTransform') or {}; n['move']=xy(r.get('Translation'),0); n['scale']=xy(r.get('Scale'),1); n['angle']=r.get('Angle',0); pv=p.get('RenderTransformPivot'); n['pivot']=xy(pv,.5); n['op']=p.get('RenderOpacity',1)
        if 'Text' in p or 'TextBlock' in t:
            a=p.get('Text') or {}; f=p.get('Font') or {}; fo=(f.get('FontObject') or {}).get('ObjectName',''); s=a.get('LocalizedString') or a.get('SourceString') or a.get('CultureInvariantString') or ''
            n.update(text=s.replace('\r\n','\n'),font=0 if 'MagistralBold' in fo else 1 if 'MagistralMedium' in fo else 2,size=f.get('Size',24),color=col(p.get('ColorAndOpacity')),just={'Center':1,'Right':2}.get(str(p.get('Justification','')).split('::')[-1],0),upper='ToUpper' in str(p.get('TextTransformPolicy','')),wrap=bool(p.get('AutoWrapText')),minw=p.get('MinDesiredWidth',0),lineh=p.get('LineHeightPercentage',1),mono=bool(f.get('bForceMonospaced')))
        if t in('Image',): brush(p.get('Brush'),n,'b'); c=col(p.get('ColorAndOpacity')); n['btint']=[round(a*b,5) for a,b in zip(n['btint'],c)]
        if t=='Border': brush(p.get('Background'),n,'b'); c=col(p.get('BrushColor')); n['btint']=[round(a*b,5) for a,b in zip(n['btint'],c)]; n['inner']=mg(p.get('Padding'),(4,2,4,2))
        if t in('Button','A2Button'):
            s=p.get('WidgetStyle') or {}; brush(s.get('Normal'),n,'b'); brush(s.get('Hovered') or s.get('Normal'),n,'o'); brush(s.get('Pressed') or s.get('Normal'),n,'d'); c=col(p.get('BackgroundColor')); n['btint']=[round(a*b,5) for a,b in zip(n['btint'],c)]; n['inner']=mg(s.get('NormalPadding')); n['off']=p.get('bIsEnabled')==False
        if t=='CheckBox':
            s=p.get('WidgetStyle') or {}; brush(s.get('UncheckedImage'),n,'b',16); brush(s.get('CheckedImage'),n,'d',16); brush(s.get('UncheckedHoveredImage'),n,'o',16); n['on']='Checked' in str(p.get('CheckedState','')) and 'Unchecked' not in str(p.get('CheckedState','')); n['inner']=mg(s.get('Padding'))
        if t=='Slider': s=p.get('WidgetStyle') or {}; brush(s.get('NormalBarImage'),n,'b',8); brush(s.get('NormalThumbImage'),n,'d',16); n.update(value=p.get('Value',0),min=p.get('MinValue',0),max=p.get('MaxValue',1),thick=s.get('BarThickness',2),btint=[round(a*b,5) for a,b in zip(n['btint'],col(p.get('SliderBarColor')))])
        if t=='ProgressBar': s=p.get('WidgetStyle') or {}; brush(s.get('BackgroundImage'),n,'b'); brush(s.get('FillImage'),n,'d'); n.update(value=p.get('Percent',0),color=col(p.get('FillColorAndOpacity')))
        if t=='SizeBox': n['w']=p.get('WidthOverride',0) if p.get('bOverride_WidthOverride') or 'WidthOverride' in p else 0; n['hh']=p.get('HeightOverride',0) if p.get('bOverride_HeightOverride') or 'HeightOverride' in p else 0
        if t=='Spacer': z=p.get('Size') or {}; n['w'],n['hh']=xy(z,0) if z else (1,1)
        if t=='WidgetSwitcher': n['active']=p.get('ActiveWidgetIndex',0)
        if t=='ScaleBox': n['down']='DownOnly' in str(p.get('StretchDirection',''))
        if t=='UniformGridPanel': n['inner']=mg(p.get('SlotPadding')); n['w']=p.get('MinDesiredSlotWidth',0); n['hh']=p.get('MinDesiredSlotHeight',0)
        if t=='ListView': n['across']='Horizontal' in str(p.get('Orientation','')); n['gap']=p.get('HorizontalEntrySpacing' if n['across'] else 'VerticalEntrySpacing',0); n['cls']=(p.get('EntryWidgetClass') or {}).get('ObjectName','').split("'")[-2].replace('_C','') if p.get('EntryWidgetClass') else ''
        if t.startswith(('WBP_','W_Common')): n['cls']=t[:-2] if t.endswith('_C') else t; n['across']=bool(p.get('Horizontal')); n['rows']=[ (q.get('LocalizedString') or q.get('SourceString') or q.get('CultureInvariantString') or '') if isinstance(q,dict) else str(q) for q in p.get('RowNames',[])]
        for s in p.get('Slots') or []:
            j=idx(s)
            if j is None: continue
            c=idx((D[j].get('Properties') or {}).get('Content'))
            if c is not None: go(c,me,D[j],None)
    tr=next(x for x in D if x['Type']=='WidgetTree' and (x.get('Properties') or {}).get('RootWidget')); go(idx(tr['Properties']['RootWidget']),-1,None,None)
    for n in N:   # the tab list scrolls, the item pages fill their panel, the narrow page buttons keep a width you can press, pictures stay inside their tile
        if w=='WBP_Customization' and n['name']=='CategoryListView': n['type']='ScrollBox'
        if w=='WBP_Customization' and n['type']=='UniformGridPanel' and 'Keyboard' not in n['name']: n['even']=True
        if n['name'] in('BackPage','NextPage'): n['minw']=20
        if w=='WBP_ItemThumbnail' and n['name']=='ItemImage': n['bsize']=[100,100]
    return dict(name=w,nodes=N)
if __name__=='__main__':
    os.makedirs(OUT,exist_ok=True); A=[]
    for w in W:
        try: A.append(conv(w))
        except Exception as e: print('FAILED',w,type(e).__name__,e)
    json.dump(dict(widgets=A),open(OUT+'ui.json','w',encoding='utf-8')); print(len(A),'menus',sum(len(a['nodes']) for a in A),'parts'); print(kinds); print('pictures',sorted(p[0] for p in pics)); print('materials',sorted(p[0] for p in mats)); nested={n.get('cls') for a in A for n in a['nodes'] if n.get('cls')}; print('nested not converted',nested-set(W)); json.dump(sorted(pics),open('F:/ODMapKit/raw/ui/pics.json','w'))
