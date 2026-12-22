"""README.md (o README.es.md, README.fr.md) -> HTML con el aspecto de GitHub (modo oscuro) e imágenes incrustadas, para verlo sin subirlo."""
import sys, re, base64, os, mimetypes
from markdown_it import MarkdownIt
src, out = sys.argv[1], sys.argv[2]
root = os.path.dirname(os.path.abspath(src))
md = MarkdownIt("commonmark", {"html": True}).enable("table").enable("strikethrough")
body = md.render(open(src, encoding="utf-8").read())

def embed(m):
    path = os.path.join(root, m.group(2))
    if not os.path.exists(path): return m.group(0)
    mime = mimetypes.guess_type(path)[0] or "image/png"
    return f'{m.group(1)}data:{mime};base64,{base64.b64encode(open(path, "rb").read()).decode()}"'
body = re.sub(r'(<img[^>]*?src=")(?!https?:|data:)([^"]+)"', embed, body)
# links between the language versions: README.es.md -> README.es.html (in the same output folder)
body = re.sub(r'href="(README(?:\.[a-z]{2})?)\.md"', lambda m: f'href="{m.group(1)}.html"', body)
lang = re.search(r'README\.([a-z]{2})\.md$', src)
lang = lang.group(1) if lang else "en"
body = body.replace('<blockquote>\n<p>[!TIP]', '<blockquote class="tip">\n<p class="tip-title">💡 Tip</p><p>')

css = """
body{margin:0;background:#0d1117;color:#e6edf3;font:16px/1.5 -apple-system,'Segoe UI',Helvetica,Arial,sans-serif}
.page{max-width:1012px;margin:32px auto;padding:32px 40px;border:1px solid #30363d;border-radius:6px}
.bar{max-width:1012px;margin:24px auto -16px;color:#7d8590;font-size:14px}
h1,h2{border-bottom:1px solid #30363d;padding-bottom:.3em;font-weight:600}
h1{font-size:2em}h2{font-size:1.5em;margin-top:24px}h3{font-size:1.25em}
a{color:#4493f8;text-decoration:none}a:hover{text-decoration:underline}
code{background:#6e768166;padding:.2em .4em;border-radius:6px;font:85% ui-monospace,Consolas,monospace}
pre{background:#161b22;padding:16px;border-radius:6px;overflow:auto}pre code{background:none;padding:0}
table{border-collapse:collapse;display:block;overflow:auto;margin:16px 0}
td,th{border:1px solid #3d444d;padding:6px 13px}tr:nth-child(2n){background:#151b23}
img{max-width:100%}hr{border:0;height:.25em;background:#30363d;margin:24px 0}
blockquote{margin:0;padding:0 1em;color:#9198a1;border-left:.25em solid #3d444d}
blockquote.tip{border-left-color:#3fb950;color:#e6edf3}.tip-title{color:#3fb950;font-weight:600;margin-bottom:0}
details{margin:16px 0}summary{cursor:pointer}
"""
html = f"""<!DOCTYPE html><html lang="{lang}"><head><meta charset="utf-8"><title>MiWidgets · README</title>
<style>{css}</style></head><body><div class="bar">README.md · vista previa local (así se verá en GitHub, modo oscuro)</div>
<article class="page">{body}</article></body></html>"""
open(out, "w", encoding="utf-8").write(html)
print(out, len(html) // 1024, "KB")
