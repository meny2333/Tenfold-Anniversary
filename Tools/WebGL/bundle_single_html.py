#!/usr/bin/env python3
"""Bundle an uncompressed Unity WebGL build into one self-contained HTML file.

Usage: bundle_single_html.py <unity_webgl_build_dir> <output.html>

What it does
  * inlines TemplateData stylesheet / favicon as data URIs
  * inlines Build/<name>.loader.js
  * base64-embeds Build/<name>.data, .framework.js and .wasm
  * installs a tiny window.fetch shim that serves those three embedded files
    under their original relative URLs (so the Unity loader still sees the
    .wasm / .js suffixes it relies on)

Only works with uncompressed builds (compressionFormat = Disabled), which is
what TenfoldWebBuild.BuildWeb produces.
"""

import base64
import mimetypes
import re
import sys
from pathlib import Path


def die(msg: str) -> "None":
    print(f"[bundle] ERROR: {msg}", file=sys.stderr)
    sys.exit(1)


def find_quoted(expr: str):
    return re.findall(r"""["']([^"']+)["']""", expr)


def resolve_build_file(src: Path, url_expr: str) -> Path:
    names = find_quoted(url_expr)
    if not names:
        die(f"cannot find file name in config expression: {url_expr!r}")
    name = names[-1]
    if name.endswith((".br", ".gz")):
        die(f"refusing compressed asset {name!r}; build must use compressionFormat = Disabled")
    base = Path(name).name
    for cand in (src / "Build" / base, src / base):
        if cand.is_file():
            return cand
    die(f"asset {name!r} not found under {src / 'Build'}")


def b64_file(path: Path) -> str:
    return base64.b64encode(path.read_bytes()).decode("ascii")


def inline_css(html: str, src: Path) -> str:
    def repl(m):
        href = m.group(1)
        p = src / href
        if not p.is_file():
            return m.group(0)
        css = p.read_text(encoding="utf-8", errors="replace")
        return f"<style>\n{css}\n</style>"

    return re.sub(
        r'<link\b[^>]*rel=["\']stylesheet["\'][^>]*href=["\']([^"\']+)["\'][^>]*>',
        repl,
        html,
        flags=re.I,
    )


def inline_favicon(html: str, src: Path) -> str:
    def repl(m):
        tag, href = m.group(0), m.group(1)
        p = src / href
        if not p.is_file():
            return tag
        mime = mimetypes.guess_type(p.name)[0] or "application/octet-stream"
        data = base64.b64encode(p.read_bytes()).decode("ascii")
        return tag.replace(href, f"data:{mime};base64,{data}")

    return re.sub(
        r'<link\b[^>]*rel=["\'](?:shortcut )?icon["\'][^>]*href=["\']([^"\']+)["\'][^>]*>',
        repl,
        html,
        flags=re.I,
    )


def main() -> None:
    if len(sys.argv) != 3:
        die("usage: bundle_single_html.py <unity_webgl_build_dir> <output.html>")
    src = Path(sys.argv[1]).resolve()
    out = Path(sys.argv[2]).resolve()
    index = src / "index.html"
    if not index.is_file():
        die(f"{index} not found")
    html = index.read_text(encoding="utf-8")

    # ---- assets referenced by the Unity config object ----
    assets = {}
    for key, mime in (
        ("dataUrl", "application/octet-stream"),
        ("frameworkUrl", "text/javascript"),
        ("codeUrl", "application/wasm"),
    ):
        m = re.search(rf"({key}\s*:\s*)([^,\n}}]+)", html)
        if not m:
            die(f"config key {key} not found in index.html")
        expr = m.group(2)
        path = resolve_build_file(src, expr)
        url_name = path.relative_to(src).as_posix()  # e.g. "Build/WebGL.data"
        assets[key] = (url_name, path, mime)
        html = html[: m.start()] + f"{m.group(1)}@@TENFOLD_EMBED:{key}@@" + html[m.end():]

    # ---- loader script -> inline ----
    loader_re = re.compile(
        r'<script\b[^>]*\bsrc=["\']([^"\']*loader\.js)["\'][^>]*>\s*</script>', re.I
    )
    lm = loader_re.search(html)
    if not lm:
        die("loader <script src=...loader.js> tag not found in index.html")
    loader_path = src / lm.group(1)
    if not loader_path.is_file():
        die(f"loader {loader_path} not found")
    loader_code = loader_path.read_text(encoding="utf-8")
    if "</script" in loader_code.lower():
        die("loader code contains </script>; cannot inline safely")
    html = html[: lm.start()] + "<script>\n" + loader_code + "\n</script>" + html[lm.end():]

    html = inline_css(html, src)
    html = inline_favicon(html, src)

    # ---- embed data + fetch shim (must run before createUnityInstance is called) ----
    entries = []
    total_embedded = 0
    for key, (name, path, mime) in assets.items():
        b64 = b64_file(path)
        total_embedded += len(b64)
        entries.append((key, name, mime, b64))

    js_entries = ",\n".join(
        f'    {key}: {{ name: "{name}", type: "{mime}", b64: "{b64}" }}' for key, name, mime, b64 in entries
    )
    shim = f"""
<script>
/* --- embedded Unity WebGL assets (single-file bundle) --- */
(function () {{
  var EMBED = {{
{js_entries}
  }};
  window.__TENFOLD_EMBED__ = {{
    dataUrl: EMBED.dataUrl.name,
    frameworkUrl: EMBED.frameworkUrl.name,
    codeUrl: EMBED.codeUrl.name
  }};
  var blobs = {{}};
  function blobFor(key) {{
    if (!blobs[key]) {{
      var e = EMBED[key];
      var bin = atob(e.b64);
      var bytes = new Uint8Array(bin.length);
      for (var i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
      blobs[key] = new Blob([bytes], {{ type: e.type }});
    }}
    return blobs[key];
  }}
  // map both the relative path and its absolute URL to an embed key
  var lookup = {{}};
  ["dataUrl", "frameworkUrl", "codeUrl"].forEach(function (key) {{
    var e = EMBED[key];
    var name = e.name || "";
    lookup[name] = key;
    try {{ lookup[new URL(name, document.baseURI).href] = key; }} catch (_) {{}}
  }});
  function resolveUrl(input) {{
    if (typeof input === "string") return input;
    if (input && typeof input.url === "string") return input.url;
    return String(input);
  }}
  var origFetch = window.fetch ? window.fetch.bind(window) : null;
  window.fetch = function (input, init) {{
    var url = resolveUrl(input);
    var key = lookup[url];
    if (!key) {{
      try {{
        var abs = new URL(url, document.baseURI).href;
        key = lookup[abs] || lookup[abs.split("?")[0].split("#")[0]];
      }} catch (_) {{}}
    }}
    if (key) {{
      return Promise.resolve(new Response(blobFor(key), {{
        status: 200,
        headers: {{ "Content-Type": EMBED[key].type, "Content-Length": String(blobFor(key).size) }}
      }}));
    }}
    return origFetch ? origFetch(input, init) : Promise.reject(new Error("fetch unavailable for " + url));
  }};
}})();
</script>
"""
    # The shim must run before the Unity bootstrap inline script calls
    # createUnityInstance(), so put it right after the opening <body> tag
    # (a <script> there executes before any script later in the body).
    bm = re.search(r"<body\b[^>]*>", html, flags=re.I)
    if bm:
        html = html[: bm.end()] + shim + html[bm.end():]
    elif "</head>" in html:
        html = html.replace("</head>", shim + "</head>", 1)
    else:
        die("could not find <body> or </head> to inject the embed shim")

    for key in ("dataUrl", "frameworkUrl", "codeUrl"):
        html = html.replace(f"@@TENFOLD_EMBED:{key}@@", f"__TENFOLD_EMBED__.{key}")
    if "@@TENFOLD_EMBED:" in html:
        die("unreplaced config placeholder remains")

    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(html, encoding="utf-8")
    print(
        f"[bundle] wrote {out} ({out.stat().st_size / 1e6:.1f} MB, embedded {total_embedded / 1e6:.1f} MB base64)"
    )


if __name__ == "__main__":
    main()
