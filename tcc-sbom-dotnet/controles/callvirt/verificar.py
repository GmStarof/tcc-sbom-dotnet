import csv, hashlib
from collections import Counter
from pathlib import Path
base=Path('.')
dirs={'original':base/'resultados-politica-original','ajustada':base/'resultados'}
allhash=set(); runs={}
for name,folder in dirs.items():
 with (folder/'comparacao.csv').open(encoding='utf-8-sig',newline='') as f:
  rows={r['cenario']:r for r in csv.DictReader(f,delimiter=';')}
 assert len(rows)==7
 assert all(r['conferiu']=='Sim' and r['analise_por_pacote']=='Sinalizado' for r in rows.values())
 assert len(list(folder.glob('*/sbom.cdx.json')))==7
 allhash.update(hashlib.sha256(p.read_bytes()).hexdigest() for p in folder.glob('*/sbom.cdx.json'))
 runs[name]=rows
 before=Counter(r['analise_por_alcancabilidade'] for r in rows.values())
 print(name,dict(before))
a,b=runs['original'],runs['ajustada']
for c in a:
 if c!='CallvirtInstancia':
  assert a[c]['analise_por_alcancabilidade']==b[c]['analise_por_alcancabilidade'],c
assert a['CallvirtInstancia']['analise_por_alcancabilidade']=='Inconclusivo'
assert b['CallvirtInstancia']['analise_por_alcancabilidade']=='Alcançável'
assert '[callvirt] ChamadorInstancia.Executar' in b['CallvirtInstancia']['evidencia']
assert 'callvirt não resolvida: IChamador.Executar' in b['CallvirtInterface']['evidencia']
assert len(allhash)==1,allhash
print('14 SBOMs byte a byte iguais | SHA-256:',next(iter(allhash)))
print('Verificação concluída: 7 cenários por política, 5 regressões preservadas.')
