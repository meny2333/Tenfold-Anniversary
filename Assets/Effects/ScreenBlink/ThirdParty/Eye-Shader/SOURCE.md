# Eye-Shader source record

- Repository: https://github.com/Sajmon101/Eye-Shader
- Author: Szymon Korus
- License: MIT (see `LICENSE.txt`)
- Fixed commit: `26be11b6970a520d3ba5c1c2b20181dd18b78f04`
- Upstream files used:
  - `Assets/scripts/Wirl.shader` -> `Wirl.upstream.txt`
  - `Assets/scripts/AddWirl.cs` -> `AddWirl.upstream.txt`
- Retrieval: the parent session extracted the raw files through Tavily because shell DNS was unavailable. The `.txt` copies preserve the extracted source body, but not byte-exact whitespace/indentation. They are provenance records, not build inputs.

## Reuse scope

The local implementation keeps the source's camera image-effect architecture (`OnRenderImage` +
`Graphics.Blit`), its normalized UV field `arg = 1.2 * (uv - 0.5)`, its quadratic `fig` term
`(arg.x^2 + (arg.y * closing)^2) * 0.4`, and its 3x3 box-blur motif. The local shader replaces the
source's radial subtractive darkening with explicit upper/lower curved eyelid boundaries and an
alpha mask, because the source does not provide full-open identity or full-closed opaque black.
The local controller replaces the source's frame-increment timing with unscaled, frame-rate
independent phase timing and fixed fast-close/slow-open durations.

No other files, scenes, Post Processing stack content, store assets, or advertising from the
upstream repository are included.
