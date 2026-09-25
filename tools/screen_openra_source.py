# screen_openra_source.py — 对源码做启发式相似性筛查。
# 学习与使用：先读 lines 和比较阈值；无匹配只表示未命中筛查，不能作为来源许可结论。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Heuristic source comparison; absence of matches is not provenance clearance."""
import argparse,json,re,subprocess
from pathlib import Path
parser=argparse.ArgumentParser(description=__doc__)
parser.add_argument('upstream', type=Path, help='Local OpenRA checkout with both C# source directories')
args=parser.parse_args()
root=Path(__file__).resolve().parents[1]; upstream=args.upstream.resolve()
if not all((upstream/name).is_dir() for name in ('OpenRA.Game','OpenRA.Mods.Common')):
    parser.error('Both OpenRA source directories are required')
def lines(path):
    result=[]
    for number,line in enumerate(path.read_text(errors='replace').splitlines(),1):
        s=re.sub(r'\s+','',line.split('//',1)[0])
        if len(s)<12 or s.startswith(('using','namespace','*','/*')): continue
        result.append((number,s))
    return result
n=8; index={}; paths=list((upstream/'OpenRA.Game').rglob('*.cs'))+list((upstream/'OpenRA.Mods.Common').rglob('*.cs'))
for path in paths:
    ls=lines(path)
    for i in range(len(ls)-n+1):
        key=tuple(s for _,s in ls[i:i+n]); index.setdefault(key,[]).append((str(path.relative_to(upstream)),ls[i][0]))
records=[]
for entry in json.loads((root/'docs/playtests/license-header-history.json').read_text()):
    path=root/entry['path']; ls=lines(path); matches=[]
    for i in range(len(ls)-n+1):
        key=tuple(s for _,s in ls[i:i+n])
        for other,line in index.get(key,[]): matches.append({'local_line':ls[i][0],'upstream_path':other,'upstream_line':line})
    records.append({'path':entry['path'],'compared_lines':len(ls),'matches':matches})
report={'upstream_url':'https://github.com/OpenRA/OpenRA','upstream_revision':subprocess.check_output(['git','rev-parse','HEAD'],cwd=upstream,text=True).strip(),'upstream_cs_files':len(paths),'method':'Exact windows of 8 consecutive retained lines after whitespace and // suffix removal; omit short (<12 characters), using, namespace and block-comment-prefix lines. Identifiers and literals remain unchanged. Heuristic screening only, not a full parser or provenance clearance.','limitations':'Does not detect renamed, rewritten, reordered or shorter copied fragments, other upstream projects, or establish original authorship.','files':records}
(root/'docs/playtests/openra-source-screen.json').write_text(json.dumps(report,indent=2)+'\n')
print(json.dumps({'upstream_files':len(paths),'local_files':len(records),'matched_windows':sum(len(r['matches']) for r in records)}))
