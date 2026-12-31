#!/usr/bin/env python3
"""Bundle an uncompressed Unity WebGL build into a directory package that fits
the Bilibili Toy platform limits (entry index.html <= 1 MB, whole package <= 50 MB).

Usage: bundle_toy_dir.py <unity_webgl_build_dir> <output_dir>

Output layout:
  output_dir/
    index.html                  (template + inlined CSS/favicon + inlined loader.js + boot shim, ~50 KB)
    payload/WebGL.data          (gzip of Build/<name>.data,  ~26 MB)
    payload/WebGL.wasm          (gzip of Build/<name>.wasm,  ~11 MB)
    payload/WebGL.framework.js  (plain copy,                ~0.5 MB)

At runtime index.html (which inlines loader.js) installs a tiny window.fetch shim that serves
"Build/<name>.data" and "Build/<name>.wasm" by fetching the gzip payloads from
./payload/ and inflating them with DecompressionStream("gzip"). framework.js
is loaded normally by the Unity loader from ./payload/.
"""

import gzip
import re
import shutil
import sys
from pathlib import Path

import bundle_single_html as single


def main() -> None:
    if len(sys.argv) != 3:
        single.die("usage: bundle_toy_dir.py <unity_webgl_build_dir> <output_dir>")
    src = Path(sys.argv[1]).resolve()
    out = Path(sys.argv[2]).resolve()
    index = src / "index.html"
    if not index.is_file():
        single.die(f"{index} not found")
    html = index.read_text(encoding="utf-8")

    # ---- files referenced by the Unity config object ----
    files = {}
    for key in ("dataUrl", "frameworkUrl", "codeUrl"):
        m = re.search(rf"({key}\s*:\s*)([^,\n}}]+)", html)
        if not m:
            single.die(f"config key {key} not found in index.html")
        files[key] = single.resolve_build_file(src, m.group(2))

    # ---- loader script (dynamic loaderUrl = ... loader.js) ----
    am = re.search(r'([A-Za-z_$][\w$]*\s*=\s*)([^;\n]*["\'][^"\'\n]*loader\.js["\'][^;\n]*)', html)
    if not am:
        single.die("no loaderUrl assignment found in index.html")
    loader_path = single.resolve_build_file(src, am.group(2))
    loader_code = loader_path.read_text(encoding="utf-8")
    if "</script" in loader_code.lower():
        single.die("loader code contains </script>; cannot inline")

    html = single.inline_css(html, src)
    html = single.inline_favicon(html, src)

    # ---- replace the template bootstrap script with our Toy boot script ----
    boot_re = re.compile(r"<script(?![^>]*\bsrc=)[^>]*>(?:(?!</script>).)*createUnityInstance(?:(?!</script>).)*</script>", re.S)
    bm = boot_re.search(html)
    if not bm:
        single.die("template bootstrap <script> (with createUnityInstance) not found")

    data_url = "Build/" + files["dataUrl"].name
    code_url = "Build/" + files["codeUrl"].name
    fw_url = "./payload/WebGL.framework.js"

    # ---- payload files ----
    payload = out / "payload"
    payload.mkdir(parents=True, exist_ok=True)
    raw_sizes = {}
    out_sizes = {}
    for key, name, compress in (
        ("dataUrl", "WebGL.data", True),
        ("codeUrl", "WebGL.wasm", True),
        ("frameworkUrl", "WebGL.framework.js", False),
    ):
        raw = files[key].read_bytes()
        raw_sizes[key] = len(raw)
        dst = payload / name
        if compress:
            dst.write_bytes(gzip.compress(raw, compresslevel=9, mtime=0))
        else:
            shutil.copyfile(files[key], dst)
        out_sizes[key] = dst.stat().st_size

    boot_script = f"""
<script>
/* ---- Toy boot: inflate ./payload gzip data/wasm on demand ---- */
(function () {{
  var DATA_URL = "{data_url}", CODE_URL = "{code_url}", FW_URL = "{fw_url}";
  var PAYLOAD = "./payload/";
  var blobPromises = {{}};
  function load(key, file, mime) {{
    if (!blobPromises[key]) {{
      if (typeof DecompressionStream === "undefined") {{
        return Promise.reject(new Error("当前浏览器版本过旧，不支持 DecompressionStream（请使用新版 Chrome / Edge / Firefox / Safari）"));
      }}
      blobPromises[key] = fetch(PAYLOAD + file).then(function (r) {{
        if (!r.ok) throw new Error("加载 " + PAYLOAD + file + " 失败 (HTTP " + r.status + ")");
        return new Response(r.body.pipeThrough(new DecompressionStream("gzip"))).blob();
      }}).then(function (blob) {{
        return new Blob([blob], {{ type: mime }});
      }});
    }}
    return blobPromises[key];
  }}
  function findKey(url) {{
    var clean = String(url).split("?")[0].split("#")[0];
    var hit = null;
    try {{
      var abs = new URL(clean, document.baseURI).href;
      if (abs === new URL(DATA_URL, document.baseURI).href) hit = "data";
      else if (abs === new URL(CODE_URL, document.baseURI).href) hit = "code";
    }} catch (_) {{}}
    if (!hit) {{
      if (clean === DATA_URL || clean === "./" + DATA_URL || clean.slice(-DATA_URL.length) === DATA_URL) hit = "data";
      else if (clean === CODE_URL || clean === "./" + CODE_URL || clean.slice(-CODE_URL.length) === CODE_URL) hit = "code";
    }}
    return hit;
  }}
  var origFetch = window.fetch ? window.fetch.bind(window) : null;
  window.fetch = function (input, init) {{
    var url = typeof input === "string" ? input : (input && typeof input.url === "string" ? input.url : String(input));
    var key = findKey(url);
    if (key === "data" || key === "code") {{
      return load(key, key === "data" ? "WebGL.data" : "WebGL.wasm",
                  key === "data" ? "application/octet-stream" : "application/wasm").then(function (blob) {{
        return new Response(blob, {{ status: 200, headers: {{
          "Content-Type": blob.type, "Content-Length": String(blob.size) }} }});
      }});
    }}
    if (!origFetch) return Promise.reject(new Error("fetch unavailable for " + url));
    return origFetch(input, init);
  }};
  window.__TENFOLD_TOY__ = {{ frameworkUrl: FW_URL }};
}})();
</script>
<script>
/* ---- embedded Unity WebGL loader (createUnityInstance) ---- */
{loader_code}
</script>
<script>
(function () {{
  var canvas = document.querySelector("#unity-canvas");
  function unityShowBanner(msg, type) {{
    var warningBanner = document.querySelector("#unity-warning");
    function updateBannerVisibility() {{
      warningBanner.style.display = warningBanner.children.length ? "block" : "none";
    }}
    var div = document.createElement("div");
    div.innerHTML = msg;
    warningBanner.appendChild(div);
    if (type == "error") div.style = "background: red; padding: 10px;";
    else {{
      if (type == "warning") div.style = "background: yellow; padding: 10px;";
      setTimeout(function () {{
        warningBanner.removeChild(div);
        updateBannerVisibility();
      }}, 5000);
    }}
    updateBannerVisibility();
  }}
  if (/iPhone|iPad|iPod|Android/i.test(navigator.userAgent)) {{
    var meta = document.createElement("meta");
    meta.name = "viewport";
    meta.content = "width=device-width, height=device-height, initial-scale=1.0, user-scalable=no, shrink-to-fit=yes";
    document.getElementsByTagName("head")[0].appendChild(meta);
    document.querySelector("#unity-container").className = "unity-mobile";
    canvas.className = "unity-mobile";
  }} else {{
    canvas.style.width = "800px";
    canvas.style.height = "600px";
  }}
  document.querySelector("#unity-loading-bar").style.display = "block";
  var config = {{
    dataUrl: "{data_url}",
    frameworkUrl: window.__TENFOLD_TOY__.frameworkUrl,
    codeUrl: "{code_url}",
    streamingAssetsUrl: "StreamingAssets",
    companyName: "DLFM",
    productName: "Tenfold_Anniversary",
    productVersion: "1.0",
    showBanner: unityShowBanner
  }};
  createUnityInstance(canvas, config, function (progress) {{
    document.querySelector("#unity-progress-bar-full").style.width = 100 * progress + "%";
  }}).then(function (unityInstance) {{
    window.unityInstance = unityInstance;
    document.querySelector("#unity-loading-bar").style.display = "none";
    var fs = document.querySelector("#unity-fullscreen-button");
    if (fs) fs.onclick = function () {{ unityInstance.SetFullscreen(1); }};
  }}).catch(function (message) {{
    unityShowBanner(String(message), "error");
  }});
}})();
</script>
"""

    html = html[: bm.start()] + boot_script.strip() + html[bm.end():]

    (out / "index.html").write_text(html, encoding="utf-8")
    index_size = (out / "index.html").stat().st_size
    total = index_size + sum(out_sizes.values())  # loader.js is inlined in index.html, not shipped separately
    print(f"[toy] index.html {index_size / 1e3:.1f} KB (limit 1024 KB)")
    for key, size in raw_sizes.items():
        print(f"[toy] {key:12s} raw {size / 1e6:6.2f} MB -> {out_sizes[key] / 1e6:6.2f} MB on disk")
    print(f"[toy] package total (without duplicate loader file): {total / 1e6:.1f} MB (limit 50 MB)")
    if index_size > 1024 * 1024:
        single.die(f"index.html is {index_size} bytes > 1 MB limit")
    if total > 50 * 1000 * 1000:
        single.die(f"package is {total} bytes > 50 MB limit")


if __name__ == "__main__":
    main()
