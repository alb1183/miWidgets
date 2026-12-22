"""Comprueba las traducciones de MiWidgets.

    python MiWidgets\\tools\\loc-check.py [carpeta MiWidgets]

Busca los textos que pasan por L.T / L.F / L.N y {l:T '...'} en el código y la XAML, y los
compara con las filas (Es, En, Fr) de Lang\\Tx.*.cs. Muestra los que no tienen traducción, los
que tienen En o Fr vacío, las filas duplicadas, las que ya no se usan y, en L.F/L.N, las que no
conservan los mismos {0}, {1}… que el español. Sale con código 1 si falta algo.
"""
import pathlib
import re
import sys

root = pathlib.Path(sys.argv[1] if len(sys.argv) > 1 else pathlib.Path(__file__).resolve().parent.parent)
skip = ("\\bin\\", "\\obj\\", "\\publish\\", "\\tools\\")

STR = r'"((?:[^"\\]|\\.)*)"'
VERBATIM = r'@"((?:[^"]|"")*)"'


ESC = {"n": "\n", "t": "\t", "r": "\r", '"': '"', "\\": "\\", "'": "'", "0": "\0"}


def unescape(s: str) -> str:
    return re.sub(r"\\(u[0-9a-fA-F]{4}|.)",
                  lambda m: chr(int(m.group(1)[1:], 16)) if len(m.group(1)) == 5 else ESC.get(m.group(1), m.group(1)), s)


def files(pattern):
    for p in root.rglob(pattern):
        if not any(x in str(p) for x in skip):
            yield p


# ---- table ----
rows = {}
dups = []
row_re = re.compile(r'\(\s*' + STR + r'\s*,\s*' + STR + r'\s*,\s*' + STR + r'\s*\)')
for p in files("Tx.*.cs"):
    for m in row_re.finditer(p.read_text(encoding="utf-8")):
        es, en, fr = (unescape(g) for g in m.groups())
        if es in rows:
            dups.append((es, p.name, rows[es][2]))
        rows[es] = (en, fr, p.name)

# ---- uses ----
used = {}
call_re = re.compile(r'\bL\.(T|F)\(\s*' + STR)
n_re = re.compile(r'\bL\.N\([^,]+,\s*' + STR + r'\s*,\s*' + STR)
xaml_re = re.compile(r"\{l:T\s+'((?:[^'])*)'\s*\}|\{l:T\s+([^'}][^}]*)\}")
for p in files("*.cs"):
    if p.name.startswith("Tx.") or p.name == "Loc.cs":
        continue
    text = p.read_text(encoding="utf-8")
    for m in call_re.finditer(text):
        used.setdefault(unescape(m.group(2)), (p.name, m.group(1)))
    for m in n_re.finditer(text):
        used.setdefault(unescape(m.group(1)), (p.name, "F"))
        used.setdefault(unescape(m.group(2)), (p.name, "F"))
for p in files("*.xaml"):
    for m in xaml_re.finditer(p.read_text(encoding="utf-8")):
        s = (m.group(1) or m.group(2)).strip()
        s = s.replace("&#x0a;", "\n").replace("&amp;", "&").replace("&lt;", "<").replace("&gt;", ">").replace("&quot;", '"')
        used.setdefault(s, (p.name, "T"))

missing = sorted((f, s) for s, (f, _) in used.items() if s not in rows)
empty = sorted((r[2], s) for s, r in rows.items() if not r[0] or not r[1])
unused = sorted((r[2], s) for s, r in rows.items() if s not in used)
ph = re.compile(r"\{\d+(?:[:,][^}]*)?\}")
badfmt = []
for s, r in rows.items():
    want = sorted(set(re.findall(r"\{(\d+)", s)))
    for t in r[:2]:
        if t and sorted(set(re.findall(r"\{(\d+)", t))) != want:
            badfmt.append((r[2], s, t))

def show(title, items, fmt):
    if not items:
        return
    print(f"\n== {title}: {len(items)}")
    for it in items:
        print("  " + fmt(it))

show("Sin traducción", missing, lambda x: f"{x[0]}: {x[1]!r}")
show("Traducción vacía", empty, lambda x: f"{x[0]}: {x[1]!r}")
show("Duplicadas", dups, lambda x: f"{x[1]} y {x[2]}: {x[0]!r}")
show("Marcadores {n} distintos", badfmt, lambda x: f"{x[0]}: {x[1]!r} -> {x[2]!r}")
show("Sin usar", unused, lambda x: f"{x[0]}: {x[1]!r}")
print(f"\n{len(used)} textos en uso, {len(rows)} filas.")
sys.exit(1 if missing or empty or badfmt else 0)
