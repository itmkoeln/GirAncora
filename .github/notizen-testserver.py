# Ahmt für den Starttest die Notizen-App von Nextcloud nach (API v1): nur lokal, Benutzer itm, Kennwort geheim
import json,base64,hashlib,re,sys
from http.server import *
from urllib.parse import urlparse,parse_qs
N={};nid=[100];FILTER=True
def tag(n): return hashlib.md5(json.dumps([n['content'],n['category'],n['title']]).encode()).hexdigest()
class H(BaseHTTPRequestHandler):
    protocol_version='HTTP/1.1'; disable_nagle_algorithm=True; wbufsize=-1
    def log_message(s,*a):pass
    def out(s,c,o=None):
        b=b'' if o is None else json.dumps(o).encode(); s.send_response(c); s.send_header('Content-Type','application/json'); s.send_header('Content-Length',str(len(b))); s.end_headers(); s.wfile.write(b)
    def do(s):
        l=int(s.headers.get('Content-Length') or 0); body=json.loads(s.rfile.read(l)) if l else {}
        if s.headers.get('Authorization')!='Basic '+base64.b64encode(b'itm:geheim').decode(): return s.out(401,{})
        u=urlparse(s.path); m=re.fullmatch(r'/nc/index\.php/apps/notes/api/v1/notes(?:/(\d+))?',u.path)
        if not m: return s.out(404,None)
        full=lambda i:dict(N[i],id=i,etag=tag(N[i]),readonly=False,modified=0,favorite=False)
        if not m[1]:
            if s.command=='GET':
                c=parse_qs(u.query).get('category',[None])[0]; return s.out(200,[full(i) for i in N if c is None or N[i]['category']==c])
            nid[0]+=1; N[nid[0]]={'content':body.get('content',''),'category':body.get('category',''),'title':body.get('title') or 'Neu'}; return s.out(200,full(nid[0]))
        i=int(m[1])
        if i not in N: return s.out(404,{})
        if s.command=='GET': return s.out(200,full(i))
        if s.command=='DELETE': del N[i]; return s.out(200,[])
        im=(s.headers.get('If-Match') or '').strip('"')
        if im and im!=tag(N[i]): return s.out(412,full(i))
        N[i].update({k:body[k] for k in('content','title','category') if k in body}); s.out(200,full(i))
    do_GET=do_POST=do_PUT=do_DELETE=do
ThreadingHTTPServer(('127.0.0.1',5240),H).serve_forever()
