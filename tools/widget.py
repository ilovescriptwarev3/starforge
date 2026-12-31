"""widget.py <WBP> : the layout of a widget blueprint, as a tree"""
import json,sys
d=json.load(open(f'F:/ODMapKit/raw/bp/{sys.argv[1]}.json',encoding='utf-8')); path=lambda o:(o or {}).get('ObjectName','').split("'")[1] if o and "'" in o.get('ObjectName','') else ''; idx=lambda o:int(o['ObjectPath'].rsplit('.',1)[1]) if o and o.get('ObjectPath','').rsplit('.',1)[-1].isdigit() and sys.argv[1] in o['ObjectPath'] else None
def short(v):
    if isinstance(v,dict):
        if 'ObjectName' in v: return path(v).split('.')[-1]+('@'+v['ObjectPath'].rsplit('.',1)[0] if sys.argv[1] not in v.get('ObjectPath','') else '')
        if 'SourceString' in v: return repr(v['SourceString'])
        if 'CultureInvariantString' in v: return repr(v['CultureInvariantString'])
        if set(v)=={'X','Y'}: return f"({v['X']:g},{v['Y']:g})"
        if 'Hex' in v and 'R' in v: return 'rgba(%s)'%','.join('%.3g'%v[k] for k in 'RGBA')
        return '{'+' '.join(f'{k}={short(q)}' for k,q in v.items() if q not in(None,[],{},''))+'}'
    if isinstance(v,list): return '['+','.join(short(q) for q in v)+']'
    return ('%g'%v) if isinstance(v,float) else str(v).split('::')[-1]
SK={'Slot','Slots','bIsVariable','bExpandedInDesigner','Navigation','DisplayLabel','PersistentGuid','bIsVolatile'}
def show(i,ind,slot):
    x=d[i]; p=x.get('Properties') or {}; print('  '*ind+f"{x['Type']} {x['Name']} [{short({k:v for k,v in slot.items() if k not in('Parent','Content')})[:260]}] "+' '.join(f'{k}={short(v)}' for k,v in p.items() if k not in SK)[:640])
    for s in p.get('Slots',[]):
        k=idx(s)
        if k is None: continue
        q=d[k].get('Properties') or {}; c=idx(q.get('Content'))
        if c is not None: show(c,ind+1,q)
for x in d:
    r=(x.get('Properties') or {}).get('RootWidget')
    if r and x['Type']=='WidgetTree': show(idx(r),0,{}); break
