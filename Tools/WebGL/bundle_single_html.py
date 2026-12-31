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
import gzip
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


def data_uri(path: Path) -> str:
    mime = mimetypes.guess_type(path.name)[0] or "application/octet-stream"
    return f"data:{mime};base64," + base64.b64encode(path.read_bytes()).decode("ascii")


def inline_css(html: str, src: Path) -> str:
    def repl(m):
        href = m.group(1)
        p = src / href
        if not p.is_file():
            return m.group(0)
        css = p.read_text(encoding="utf-8", errors="replace")

        # inline url(...) references relative to the stylesheet
        def url_repl(um):
            ref = um.group(1).strip().strip("'\"")
            if ref.startswith(("data:", "http:", "https:", "//", "#")):
                return um.group(0)
            up = (p.parent / ref).resolve()
            if up.is_file():
                return f'url("{data_uri(up)}")'
            return um.group(0)

        css = re.sub(r"url\(([^)]+)\)", url_repl, css)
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

    # ---- loader script ----
    # Two template styles exist:
    #   (a) <script src="Build/WebGL.loader.js"></script>            (older)
    #   (b) var loaderUrl = buildUrl + "/WebGL.loader.js";
    #       script.src = loaderUrl; script.onload = () => {...};   (Unity 6 default)
    # For (a) the loader code is inlined directly; for (b) the assignment is
    # redirected to a blob: URL created from the embedded loader bytes, so the
    # template's own dynamic-loading + onload code keeps working offline.
    loader_re = re.compile(
        r'<script\b[^>]*\bsrc=["\']([^"\']*loader\.js)["\'][^>]*>\s*</script>', re.I
    )
    lm = loader_re.search(html)
    loader_entry = None  # (name, mime, b64) to add to EMBED
    if lm:
        loader_path = src / lm.group(1)
        if not loader_path.is_file():
            die(f"loader {loader_path} not found")
        loader_code = loader_path.read_text(encoding="utf-8")
        if "</script" in loader_code.lower():
            die("loader code contains </script>; cannot inline safely")
        html = html[: lm.start()] + "<script>\n" + loader_code + "\n</script>" + html[lm.end():]
    else:
        am = re.search(
            r'([A-Za-z_$][\w$]*\s*=\s*)([^;\n]*["\'][^"\'\n]*loader\.js["\'][^;\n]*)', html
        )
        if not am:
            die(
                "no loader reference found in index.html (neither <script src=...loader.js> "
                "nor a '= ... loader.js' assignment). First 800 chars:\n" + html[:800]
            )
        loader_path = resolve_build_file(src, am.group(2))
        loader_b64 = b64_file(loader_path)
        loader_name = f"./{loader_path.relative_to(src).as_posix()}"
        html = html[: am.start(2)] + "@@TENFOLD_EMBED:loaderUrl@@" + html[am.end(2):]
        loader_entry = (loader_name, "text/javascript", loader_b64)

    html = inline_css(html, src)
    html = inline_favicon(html, src)

    # ---- embed data + fetch shim (must run before createUnityInstance is called) ----
    # data and wasm are fetched through our async fetch shim, so they can be
    # gzip-compressed and inflated in the browser with DecompressionStream.
    # loader.js / framework.js are needed as blob URLs synchronously at page
    # start and are tiny (~0.5 MB), so they stay uncompressed.
    ASYNC_GZIP_KEYS = ("dataUrl", "codeUrl")
    entries = []
    raw_total = 0
    stored_total = 0
    for key, (name, path, mime) in assets.items():
        raw = path.read_bytes()
        raw_total += len(raw)
        if key in ASYNC_GZIP_KEYS:
            payload = gzip.compress(raw, compresslevel=9, mtime=0)
            enc = "gzip"
        else:
            payload = raw
            enc = ""
        b64 = base64.b64encode(payload).decode("ascii")
        stored_total += len(b64)
        entries.append((key, name, mime, enc, b64))
    if loader_entry is not None:
        name, mime, b64 = loader_entry
        raw_total += len(base64.b64decode(b64))
        stored_total += len(b64)
        entries.append(("loaderUrl", name, mime, "", b64))

    def js_entry(key, name, mime, enc, b64):
        enc_part = f', enc: "{enc}"' if enc else ""
        return f'    {key}: {{ name: "{name}", type: "{mime}"{enc_part}, b64: "{b64}" }}'

    js_entries = ",\n".join(js_entry(*e) for e in entries)
    has_loader_blob = loader_entry is not None
    shim = f"""
<script>
/* --- embedded Unity WebGL assets (single-file bundle; data/wasm gzip-compressed) --- */
(function () {{
  var EMBED = {{
{js_entries}
  }};
  var rawBlobs = {{}};
  var pending = {{}};
  function bytesOf(e) {{
    var bin = atob(e.b64);
    var bytes = new Uint8Array(bin.length);
    for (var i = 0; i < bin.length; i++) bytes[i] = bin.charCodeAt(i);
    return bytes;
  }}
  // synchronous blob, only for entries stored uncompressed (loader.js, framework.js)
  function rawBlobFor(key) {{
    if (!rawBlobs[key]) {{
      var e = EMBED[key];
      rawBlobs[key] = new Blob([bytesOf(e)], {{ type: e.type }});
    }}
    return rawBlobs[key];
  }}
  // async blob: inflates gzip entries with DecompressionStream (Chrome 80+, Firefox 113+, Safari 16.4+)
  function blobFor(key) {{
    if (!pending[key]) {{
      var e = EMBED[key];
      var bytes = bytesOf(e);
      if (e.enc === "gzip") {{
        if (typeof DecompressionStream === "undefined") {{
          return Promise.reject(new Error(
            "This browser is too old to inflate the embedded Unity WebGL data (DecompressionStream is missing). " +
            "Please use a current Chrome, Edge, Firefox or Safari."));
        }}
        pending[key] = new Response(
          new Blob([bytes]).stream().pipeThrough(new DecompressionStream("gzip"))
        ).blob();
      }} else {{
        pending[key] = Promise.resolve(new Blob([bytes], {{ type: e.type }}));
      }}
    }}
    return pending[key];
  }}
  window.__TENFOLD_EMBED__ = {{
    dataUrl: EMBED.dataUrl.name,
    // the Unity loader pulls framework.js in with a <script src=...> tag,
    // so it has to be a real URL: serve it from a blob
    frameworkUrl: URL.createObjectURL(rawBlobFor("frameworkUrl")),
    codeUrl: EMBED.codeUrl.name{',\n    loaderUrl: URL.createObjectURL(rawBlobFor("loaderUrl"))' if has_loader_blob else ''}
  }};
  var FETCH_KEYS = ["dataUrl", "frameworkUrl", "codeUrl"];
  // map the relative path and its absolute URL to an embed key
  var lookup = {{}};
  FETCH_KEYS.forEach(function (key) {{
    var name = EMBED[key].name || "";
    lookup[name] = key;
    try {{ lookup[new URL(name, document.baseURI).href] = key; }} catch (_) {{}}
  }});
  function findKey(url) {{
    if (lookup[url]) return lookup[url];
    var clean = url.split("?")[0].split("#")[0];
    if (lookup[clean]) return lookup[clean];
    try {{
      var abs = new URL(url, document.baseURI).href;
      if (lookup[abs]) return lookup[abs];
    }} catch (_) {{}}
    // blob:/resolved variants (e.g. when the loader's scriptDirectory is the blob URL)
    for (var i = 0; i < FETCH_KEYS.length; i++) {{
      var k = FETCH_KEYS[i], n = EMBED[k].name;
      if (clean.length >= n.length && clean.indexOf(n, clean.length - n.length) !== -1) return k;
    }}
    return null;
  }}
  function resolveUrl(input) {{
    if (typeof input === "string") return input;
    if (input && typeof input.url === "string") return input.url;
    return String(input);
  }}
  var origFetch = window.fetch ? window.fetch.bind(window) : null;
  window.fetch = function (input, init) {{
    var url = resolveUrl(input);
    var key = findKey(url);
    if (key) {{
      return blobFor(key).then(function (blob) {{
        return new Response(blob, {{
          status: 200,
          headers: {{ "Content-Type": EMBED[key].type, "Content-Length": String(blob.size) }}
        }});
      }});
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

    for key in ("dataUrl", "frameworkUrl", "codeUrl", "loaderUrl"):
        html = html.replace(f"@@TENFOLD_EMBED:{key}@@", f"__TENFOLD_EMBED__.{key}")
    if "@@TENFOLD_EMBED:" in html:
        die("unreplaced config placeholder remains")

    out.parent.mkdir(parents=True, exist_ok=True)
    out.write_text(html, encoding="utf-8")
    print(
        f"[bundle] wrote {out} ({out.stat().st_size / 1e6:.1f} MB; assets raw {raw_total / 1e6:.1f} MB -> "
        f"embedded {stored_total / 1e6:.1f} MB base64, data/wasm gzip-compressed)"
    )


if __name__ == "__main__":
    main()
