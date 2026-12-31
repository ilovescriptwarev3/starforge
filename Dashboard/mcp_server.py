"""Lets an AI build in Starforge: an MCP server (stdio) for Claude and others. It talks to the dashboard on this PC, which has to be running.
Claude Code:  claude mcp add starforge -- python F:/ODMapKit/Dashboard/mcp_server.py"""
import sys,json,os,urllib.request,urllib.error
LINK=os.environ.get('DASHBOARD_LINK') or os.path.join(os.path.dirname(os.path.abspath(__file__)),'link.json')
ABOUT="""Builds in the level editor of the VR game Starforge. What you place shows up within about two seconds for everybody on the servers this PC's dashboard runs, and stays.
Space: metres, measured from the middle of the building plot. x and y run along the ground, z is up, the ground is about z = 0. The plot is roughly 60 x 60 m of open floor; players are about 1.5 m tall and get around by pushing off things with their hands, so leave gaps of 2 m or more.
The station is a ring around the players: far from the plot the ground is tipped, and at the other side it is overhead. Rotation is [pitch, yaw, roll] in degrees, counted from the ground of the place itself, so [0,0,0] always stands upright there; yaw turns a thing on that ground. where_are_players also says which way is up at each player. low and high of a part are its corners before turning, measured from the point that position sets: to stand a part on the ground give it z = -low[2] (times its scale).
Start with see_level and find_parts. Parts with "works": true do something: boost pads throw you, the arenas hold real matches, traps turn, screens can be used. Arenas are 50 to 180 m long and keep their size: put them well away from the middle, for example 100 m up or to the side.
Place many parts in one call. undo takes back the last call."""
V3={'type':'array','items':{'type':'number'},'minItems':3,'maxItems':3}
PART={'name':{'type':'string','description':'a name of your own for it'},'position':dict(V3,description='metres: x, y along the ground, z up'),'rotation':dict(V3,description='pitch, yaw, roll in degrees'),'scale':{'description':'one number, or three for x, y, z','anyOf':[{'type':'number'},V3]},'colour':{'type':'string','description':"one of the part's colours"}}
def T(name,about,op,props=None,need=(),read=False,destroy=False): return dict(op=op,tool=dict(name=name,description=about,inputSchema=dict(type='object',properties=props or {},required=list(need)),annotations=dict(readOnlyHint=read,destructiveHint=destroy,openWorldHint=False)))
TOOLS=[
 T('find_parts','Look up what can be placed: names, sizes in metres, colours, and which parts do something. Without a search it lists the folders and the working pieces first.','parts',{'search':{'type':'string','description':'words that must all be in the name or folder, like "floor 4m" or "boost"'},'folder':{'type':'string'},'limit':{'type':'integer','minimum':1,'maximum':200}},read=True),
 T('see_level','What is built now: every part with its id, place, turn, size and colour (200 at a time).','level',{'from':{'type':'integer','minimum':0}},read=True),
 T('place_parts','Puts parts into the level, up to 500 in one call. Everybody on the server sees them.','place',{'parts':{'type':'array','minItems':1,'maxItems':500,'items':dict(type='object',properties=dict(part={'type':'string','description':'the part name from find_parts'},**PART),required=['part','position'])}},['parts']),
 T('change_parts','Moves, turns, resizes, recolours or renames parts that are there. Give the id and only what changes.','change',{'changes':{'type':'array','minItems':1,'items':dict(type='object',properties=dict(id={'type':'string'},part={'type':'string','description':'swap it for another part'},**PART),required=['id'])}},['changes']),
 T('remove_parts','Takes parts out of the level. ids is a list, or "all" to empty it. undo brings them back.','remove',{'ids':{'anyOf':[{'type':'array','items':{'type':'string'}},{'type':'string','enum':['all']}]}},['ids'],destroy=True),
 T('undo','Takes back the last place, change, remove or open.','undo'),
 T('list_levels','The saved levels, and which one is on the station.','levels',read=True),
 T('open_level','Shows another saved level on the station, or starts a new empty one. The old one stays saved.','open',{'name':{'type':'string'},'new':{'type':'boolean','description':'make it when there is none with that name'}},['name']),
 T('where_are_players','Where everybody on the Orion servers is now, in the same metres as the level, for building next to them.','players',read=True)]
def ask(op,b):
    try: k=json.load(open(LINK,encoding='utf-8')); q=urllib.request.Request(k['url']+'/build/'+op,json.dumps(b).encode(),{'x-api-key':k['api_key'],'Content-Type':'application/json'}); return json.load(urllib.request.urlopen(q,timeout=20)),False
    except urllib.error.HTTPError as e:
        try: return json.load(e).get('error','the dashboard said no'),True
        except ValueError: return f'the dashboard answered {e.code}',True
    except (OSError,ValueError,KeyError): return 'The Starforge dashboard is not running on this PC. Start it with Dashboard/"Start dashboard.bat", then try again.',True
def answer(m):
    k,p=m.get('method'),m.get('params') or {}
    if k=='initialize': return dict(protocolVersion=p.get('protocolVersion') if p.get('protocolVersion') in('2024-11-05','2025-03-26','2025-06-18','2025-11-25') else '2025-06-18',capabilities=dict(tools={}),serverInfo=dict(name='starforge',title='Starforge level editor',version='1.0'),instructions=ABOUT)
    if k=='ping': return {}
    if k=='tools/list': return dict(tools=[t['tool'] for t in TOOLS])
    if k=='tools/call':
        t=next((t for t in TOOLS if t['tool']['name']==p.get('name')),None)
        if not t: raise KeyError('unknown tool')
        r,bad=ask(t['op'],p.get('arguments') or {}); return dict(content=[dict(type='text',text=r if isinstance(r,str) else json.dumps(r,ensure_ascii=False,separators=(',',':')))],isError=bad)
    raise KeyError('unknown method')
def main():
    sys.stdin.reconfigure(encoding='utf-8'); sys.stdout.reconfigure(encoding='utf-8',newline='\n')
    for line in sys.stdin:
        if not line.strip(): continue
        out=None
        try: m=json.loads(line)
        except ValueError: out=dict(jsonrpc='2.0',id=None,error=dict(code=-32700,message='not JSON')); m={}
        if isinstance(m,dict) and 'id' in m and 'method' in m:
            try: out=dict(jsonrpc='2.0',id=m['id'],result=answer(m))
            except KeyError as e: out=dict(jsonrpc='2.0',id=m['id'],error=dict(code=-32601,message=str(e.args[0])))
            except Exception as e: out=dict(jsonrpc='2.0',id=m['id'],error=dict(code=-32603,message=repr(e)))
        if out: sys.stdout.write(json.dumps(out,ensure_ascii=False)+'\n'); sys.stdout.flush()
if __name__=='__main__': main()
