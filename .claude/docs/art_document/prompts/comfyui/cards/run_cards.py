# PC で動かす: ComfyUI(127.0.0.1:8188)へ jobs.json を 1 枚ずつ入れる。ほかの生成が並んでいる間は待つ。
# 使い方: python run_cards.py jobs.json <enemy-zimage.api.json> <保存先> [id ...]
import json,sys,time,os,urllib.request,urllib.parse
B="http://127.0.0.1:8188"
def get(p): return json.load(urllib.request.urlopen(B+p,timeout=30))
def post(p,d): return json.load(urllib.request.urlopen(urllib.request.Request(B+p,json.dumps(d).encode(),{"Content-Type":"application/json"}),timeout=30))
J=json.load(open(sys.argv[1],encoding="utf-8")); base=json.load(open(sys.argv[2],encoding="utf-8")); out=sys.argv[3]; only=sys.argv[4:]
os.makedirs(out,exist_ok=True)
for k in ("20","21","22","23","25"): base.pop(k,None)
base["6"]["inputs"].update(width=J["width"],height=J["height"])
for j in J["jobs"]:
    if only and j["id"] not in only: continue
    for s in j.get("seeds",J["seeds"]):
        fn=os.path.join(out,f"{j['id']}_{s}.png")
        if os.path.exists(fn): continue
        while True:
            q=get("/queue")
            if not q["queue_running"] and not q["queue_pending"]: break
            time.sleep(5)
        g=json.loads(json.dumps(base)); g["4"]["inputs"]["text"]=j["text"]; g["8"]["inputs"]["seed"]=s; g["24"]["inputs"]["filename_prefix"]="ocb/card_"+j["id"]
        pid=post("/prompt",{"prompt":g})["prompt_id"]
        while pid not in (h:=get("/history/"+pid)): time.sleep(1)
        im=h[pid]["outputs"]["24"]["images"][0]
        open(fn,"wb").write(urllib.request.urlopen(B+"/view?"+urllib.parse.urlencode(im)).read()); print(fn,flush=True)
