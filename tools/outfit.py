"""outfit.py : the cosmetics you can own and what quests pay -> Station/Data/outfit.json. Two kinds only: what every new player starts with (BundleDefaultInventory), and what the game gives for finishing a quest line (KnownRewards + the quest book). What the game sells is left out on purpose."""
import json,re,os
R='F:/ODMapKit/raw/body/'; J=lambda n:json.load(open(R+n+'.json',encoding='utf-8'))[0]['Rows']; C=J('DT_ItemCatalogMetadata'); B=J('DT_ItemOnlineBundleMetadata'); T={}
ids=lambda k:re.findall(r'"RowName": "([^"]+)"',json.dumps(B[k])); SL={'ColorPreset':8,'ChassisEyes':4,'ChassisPattern':3,'Team':18,'HeartBallPattern':6,'Badge':17}; out=[]; hexc=lambda c:'#'+c['Hex'][-6:]
def item(k,quest=''):
    h=C[k]['ItemMetadataHandle']['TableRowHandle']; t=h['DataTable']['ObjectPath'].split('/')[-1][:-2]
    if not os.path.exists(R+t+'.json'): return
    r=T.setdefault(t,J(t)).get(h['RowName'])
    if t=='DT_ItemHeartballMeshMetadata': r=r or dict(DisplayName='Default',ItemType='::HeartBallMesh')
    if not r: return
    ty=r['ItemType'].split('::')[-1]; s=SL.get(ty) or (25 if ty=='HeartBallMesh' else 20 if k.startswith('WearableShoulder') else 0)
    if not s: return
    n=r['DisplayName'] or k; n=n[n.find(':')+1:].strip(); i=(r.get('TextureArrayEntry') or {}).get('TextureIndex',0); out.append(dict(id=k,slot=s,quest=quest,name=n,icon=C[k]['Icon'].get('AssetPathName','').split('.')[-1] or (f'TeamLogo_{i:02d}' if ty=='Team' else ''),index=i,colors=[hexc(r[c]) for c in('PrimaryColor','SecondaryColor','TertiaryColor','EmissiveColor') if c in r]))
for k in ids('BundleDefaultInventory'): item(k)
# rewards: a code per reward (its bytes are written the other way round in the quest book)
W={}
for x in json.load(open('F:/ODMapKit/raw/bp/KnownRewards.json',encoding='utf-8')):
    for r in (x.get('Properties') or {}).get('Rewards',[]): w=r['Key'].replace('-',''); W[''.join(bytes.fromhex(w[i:i+8])[::-1].hex() for i in range(0,32,8))]=[(c['InGameId'],c['Quantity']) for c in r['Value'].get('InventoryChanges',[])]
Q={r['QuestID']:[i for q in r['QuestRewards'] for t in q['TransactionIDs'] for i in W.get(t,[])] for r in json.load(open('F:/ODMapKit/raw/quests.json'))['Rewards']['PermanentRewards']}; pay=[]
for l in json.load(open('F:/ODMapKit/Station/Data/quests.json'))['lines']:
    g=Q.get(l['id'],[]); pay.append(dict(quest=l['key'],driftium=sum(n for k,n in g if k=='HardCurrencyDriftium')))
    for k,n in g:
        if not k.startswith('HardCurrency') and k in C: item(k,l['key'])
json.dump(dict(items=out,pay=pay,worn=[i for i in ids('BundleDefaultEquippedItems') if any(o['id']==i for o in out)]),open('F:/ODMapKit/Station/Data/outfit.json','w'),indent=0); print(len(out),'items,',sum(o['quest']!='' for o in out),'from quests'); [print(' ',p['quest'],p['driftium'],[o['name'] for o in out if o['quest']==p['quest']]) for p in pay]
