import json,collections
s=json.load(open('raw/station.json',encoding='utf-8')); a=collections.defaultdict(list)
for p in s['place']:
    if 'GrabConveyor' in p['actor']: a[(p['level'],p['label'])].append(p)
print(len(a)); lv=collections.Counter()
for (l,n),v in sorted(a.items()):
    lv[l.split('>')[-1]]+=1; print(l.split('>')[-1],n,len(v),v[0]['mats'][0].split('.')[-1] if v[0]['mats'] else '-',v[0]['mesh'].split('.')[-1],'scale',[round(sum(x*x for x in v[0]['m'][i:i+3])**.5,2) for i in(0,4,8)],'spl' if 'spline' in v[0] else 'NO',{k:x for k,x in v[0].get('spline',{}).items() if 'Scale' in k or 'Offset' in k or 'Roll' in k})
print(lv)
