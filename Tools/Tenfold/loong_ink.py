"""Paint an authentic Chinese Shuimohua (水墨画) handscroll of The Loong (中国龙),
modeled directly on Chen Rong's Southern Song masterpiece 《九龙图》(Nine Dragons) and
Dancing Line's official 《龙 / The Loong》水墨山水设定:
-三停九似: 角似鹿、头似驼、眼似兔/炯目、项似蛇、腹似蜃、鳞似鲤、爪似鹰、掌似虎、耳似牛
-技法: 泼墨成云、噀水成雾、中锋铁线描骨、侧锋晕染、鳞甲钩勒、飞白扫尾、焦墨点睛、朱砂钤印
Outputs Assets/Levels/Tenfold/LoongScroll.png (2048x1024 RGBA) and a scratch preview for inspection.
"""
import math
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

W, H = 2048, 1024
rng = np.random.default_rng(1244) # 1244 AD: Chen Rong's Nine Dragons (淳祐甲辰)

# 1. Warm Xuan rice-paper texture (宣纸纹理 + 透明云边溶入画境)
yy, xx = np.mgrid[0:H, 0:W].astype(np.float32)
nx, ny = xx / W, yy / H

# Multi-octave smooth noise for splash-ink clouds (泼墨成云)
def fbm(scale_x, scale_y, octaves=5, seed_off=0):
    acc = np.zeros((H, W), dtype=np.float32)
    amp = 0.5
    for o in range(octaves):
        gh = max(4, int(scale_y * (2 ** o)))
        gw = max(8, int(scale_x * (2 ** o)))
        r = np.random.default_rng(1244 + seed_off + o * 97)
        grid = r.uniform(-1.0, 1.0, (gh, gw)).astype(np.float32)
        im = Image.fromarray(((grid * 0.5 + 0.5) * 255).astype(np.uint8)).resize((W, H), Image.Resampling.BICUBIC)
        acc += (np.asarray(im, dtype=np.float32) / 255.0 * 2.0 - 1.0) * amp
        amp *= 0.52
    return acc

paper_fiber = fbm(24, 12, 4, 10) * 0.025 + fbm(96, 48, 3, 40) * 0.015
base_rgb = np.stack([
    0.958 + paper_fiber,
    0.946 + paper_fiber * 0.95,
    0.912 + paper_fiber * 0.85,
], axis=-1)

# Background distant Shuimohua karst mountain silhouettes & splash-ink clouds behind the dragon
cloud_field = fbm(7, 4, 5, 200)
mist_field = fbm(11, 6, 4, 500)

# Distant layered ink mountains along the lower half of the scroll
for idx, (amp, freq, phase, base_y, shade, blur_r) in enumerate([
    (0.13, 8.5, 0.4, 0.58, 0.78, 14),  # Far pale ink peaks (远山淡墨)
    (0.16, 11.2, 2.1, 0.66, 0.60, 8),  # Mid wash peaks (中景水墨)
    (0.14, 15.0, 4.3, 0.76, 0.40, 4),  # Near karst ridges (近峰浓墨)
]):
    ridge = base_y - amp * (0.55 + 0.45 * np.sin(nx * freq + phase)) - 0.05 * np.sin(nx * freq * 2.3 + idx)
    ridge -= 0.035 * cloud_field
    mask = np.clip((ny - ridge) * 38.0, 0.0, 1.0)
    # Fade mountain roots into bright waist-mist (山腰泼墨白雾)
    waist_fade = np.clip(1.0 - (ny - ridge) * 3.1, 0.15, 1.0)
    m_img = Image.fromarray((mask * waist_fade * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(blur_r))
    m_arr = np.asarray(m_img, dtype=np.float32) / 255.0
    ink_col = np.array([shade * 0.96, shade * 0.98, shade * 1.02], dtype=np.float32)
    base_rgb = base_rgb * (1.0 - m_arr[..., None] * 0.68) + ink_col * (m_arr[..., None] * 0.68)

# Dramatic Chen Rong Swirling Splash-Ink Storm Clouds (泼墨翻腾云气 — dark ink swirls contrasting white cloud bellies)
swirl = np.clip(0.5 + 0.55 * cloud_field + 0.25 * mist_field, 0.0, 1.0)
cloud_band = np.exp(-((ny - (0.46 + 0.10 * np.sin(nx * 5.2))) ** 2) / 0.065)
wash_amt = np.clip((swirl - 0.42) * 1.35, 0.0, 0.62) * cloud_band
base_rgb = base_rgb * (1.0 - wash_amt[..., None]) + np.array([0.23, 0.25, 0.28], dtype=np.float32) * wash_amt[..., None]

canvas = Image.fromarray((np.clip(base_rgb, 0, 1) * 255).astype(np.uint8)).convert("RGBA")

# Separate high-res supersampled ink drawing layer for crisp calligraphic brush strokes
SS = 2
SW, SH = W * SS, H * SS
dragon_layer = Image.new("RGBA", (SW, SH), (0, 0, 0, 0))
draw = ImageDraw.Draw(dragon_layer)

def P(x, y):
    return (x * SS, y * SS)

def catmull_rom(pts, samples_per_seg=48):
    pts = [pts[0]] + list(pts) + [pts[-1]]
    out = []
    for i in range(1, len(pts) - 2):
        p0, p1, p2, p3 = [np.array(p, dtype=np.float64) for p in pts[i-1:i+3]]
        for j in range(samples_per_seg):
            t = j / samples_per_seg
            t2, t3 = t * t, t * t * t
            q = 0.5 * ((2 * p1) + (-p0 + p2) * t + (2*p0 - 5*p1 + 4*p2 - p3) * t2 + (-p0 + 3*p1 - 3*p2 + p3) * t3)
            out.append(q)
    out.append(np.array(pts[-2], dtype=np.float64))
    return np.array(out)

def brush_stroke(pts, w0, w1, color, alpha0=245, alpha1=200, dry_split=False):
    curve = catmull_rom(pts, 28)
    n = len(curve)
    for i in range(n - 1):
        u = i / max(1, n - 1)
        r = (w0 * (1 - u) + w1 * u) * SS * 0.5
        a = int(alpha0 * (1 - u) + alpha1 * u)
        if r < 0.6 or a <= 2:
            continue
        x0, y0 = curve[i] * SS
        x1, y1 = curve[i + 1] * SS
        draw.line([(x0, y0), (x1, y1)], fill=(*color, a), width=max(1, int(round(r * 2))))
        if r > 2.2:
            draw.ellipse([x0 - r, y0 - r, x0 + r, y0 + r], fill=(*color, a))
        if dry_split and u > 0.35:
            # Feibai (飞白) dry-brush hair splits near the tip
            dx, dy = x1 - x0, y1 - y0
            ln = math.hypot(dx, dy) + 1e-6
            nx_p, ny_p = -dy / ln, dx / ln
            for off in (-0.52, 0.18):
                sx, sy = x0 + nx_p * r * off, y0 + ny_p * r * off
                draw.line([(sx, sy), (x1 + nx_p * r * off, y1 + ny_p * r * off)],
                          fill=(244, 240, 230, int(135 * (u - 0.35) / 0.65)), width=max(1, int(r * 0.36)))

# 2. Chen Rong 《九龙图》 Grand Coiling Serpentine Dragon Spine (三停九似 · 腾骧盘旋之势)
# Notice why a Chinese Loong NEVER looks like a shrimp:
# - Long serpentine S-coiling body weaving THROUGH clouds (partially veiled & emerging — "神龙见首不见尾 / 云中潜现")!
# - Distinct elongated camel-like head (头似驼) with open roaring/chanting jaws, long stag antlers (角似鹿),
#   flowing mane & long sweeping whiskers, and FOUR powerful eagle-taloned limbs reaching out from the coils!
spine_ctrl = [
    (495, 425),   # Neck behind head (head faces LEFT toward the Dragon Pearl at ~235, 455)
    (610, 320),   # Arching muscular fore-neck rising proudly
    (770, 285),   # Fore-shoulder crest (Front limbs attach here!)
    (935, 430),   # Plunging down into a churning ink-cloud bank
    (1095, 585),  # Lower coil trough (veiled in mist)
    (1265, 465),  # Rising powerfully out of the cloud bank
    (1415, 305),  # High rear-back arch (Hind limbs attach here!)
    (1575, 395),  # Descending posterior coil
    (1710, 520),  # Whipping upward toward tail
    (1835, 430),  # Sweeping calligraphic tail flourish
    (1930, 315),  # Feibai brush-tip tail end
]
spine = catmull_rom(spine_ctrl, 42)
N = len(spine)

# Compute tangents, normals, and anatomical body radius along the 3-section (三停) dragon body
tangents = np.zeros_like(spine)
tangents[1:-1] = spine[2:] - spine[:-2]
tangents[0] = spine[1] - spine[0]
tangents[-1] = spine[-1] - spine[-2]
tangents /= (np.linalg.norm(tangents, axis=1, keepdims=True) + 1e-8)
# Normal pointing toward dorsal crest (upward on screen = negative Y when moving left-to-right)
normals = np.stack([tangents[:, 1], -tangents[:, 0]], axis=1)

def body_radius(u):
    # Neck narrower -> strong chest -> supple waist -> graceful long taper to whip tail
    if u < 0.12:
        return 27.0 + 13.0 * math.sin(u / 0.12 * math.pi * 0.5)
    elif u < 0.65:
        return 40.0 * (1.0 - 0.22 * ((u - 0.12) / 0.53))
    else:
        t = (u - 0.65) / 0.35
        return 31.2 * ((1.0 - t) ** 1.25) + 2.0

# Draw Dorsal Fin / Flowing Ink Mane Plumes along the spine FIRST (behind body & overlapping scales)
for i in range(4, N - 8, 5):
    u = i / (N - 1)
    r = body_radius(u)
    p = spine[i]
    n_vec = normals[i]
    t_vec = tangents[i]
    fin_h = r * (0.78 + 0.25 * math.sin(u * 38.0))
    p_base = p + n_vec * (r * 0.82)
    p_mid = p_base + n_vec * (fin_h * 0.65) + t_vec * (r * 0.45)
    p_tip = p_base + n_vec * fin_h + t_vec * (r * 1.15)
    brush_stroke([p_base, p_mid, p_tip], max(2.2, r * 0.15), 1.0, (24, 27, 33), 230, 80)

# Draw the Serpentine Body with authentic Shuimohua volume:
# Dark pine-soot dorsum (焦墨背脊), mid-ink muscular flank (浓淡墨身), pale clam-belly scutes (腹似蜃留白)
for i in range(N - 1):
    u = i / (N - 1)
    r0, r1 = body_radius(u), body_radius((i + 1) / (N - 1))
    p0, p1 = spine[i], spine[i + 1]
    n0, n1 = normals[i], normals[i + 1]
    # 7 cross-sectional ink bands from dorsal (+1.0) to ventral (-1.0)
    bands = [
        (0.62, 1.00, (20, 23, 28), 252),   # Dorsal burnt-ink outline & spine
        (0.22, 0.66, (44, 48, 56), 248),   # Upper dark-ink flank
        (-0.22, 0.26, (82, 88, 97), 244),  # Mid sumi-wash body
        (-0.62, -0.18, (148, 153, 160), 240), # Lower silvery wash
        (-0.96, -0.56, (226, 223, 214), 246), # Pale Xuan-paper clam belly (蜃腹)
        (-1.02, -0.84, (34, 38, 45), 235),    # Crisp calligraphic ventral contour line!
    ]
    for b_lo, b_hi, col, alp in bands:
        poly = [
            P(*(p0 + n0 * (r0 * b_lo))),
            P(*(p1 + n1 * (r1 * b_lo))),
            P(*(p1 + n1 * (r1 * b_hi))),
            P(*(p0 + n0 * (r0 * b_hi))),
        ]
        draw.polygon(poly, fill=(*col, alp))

# Authentic Carp Scales (鳞似鲤 — overlapping crescent ink hook-lines across the body!) & Belly Scutes (腹甲横纹)
for i in range(5, N - 14, 4):
    u = i / (N - 1)
    r = body_radius(u)
    if r < 9.0:
        continue
    p = spine[i]
    n_vec, t_vec = normals[i], tangents[i]
    # Belly scute cross-lines (蜃腹节纹 — subtle traditional lines on the underside only)
    b_top = p - n_vec * (r * 0.56)
    b_bot = p - n_vec * (r * 0.96)
    b_mid = (b_top + b_bot) * 0.5 + t_vec * (r * 0.16)
    brush_stroke([b_top, b_mid, b_bot], 1.6, 1.2, (58, 63, 72), 175, 160)
    # 3 staggered rows of crescent carp scales along the upper & middle flank
    rows = [0.52, 0.16, -0.20]
    for r_idx, row_off in enumerate(rows):
        if (i // 4 + r_idx) % 2 == 0:
            sc = p + n_vec * (r * row_off) + t_vec * (r * 0.15 * (r_idx % 2))
            sr = r * 0.24
            a0 = sc + n_vec * (sr * 0.72) - t_vec * (sr * 0.45)
            a1 = sc + t_vec * (sr * 0.65)
            a2 = sc - n_vec * (sr * 0.72) - t_vec * (sr * 0.45)
            alp = 215 if r_idx < 2 else 155
            brush_stroke([a0, a1, a2], 1.7, 1.3, (18, 21, 26), alp, alp - 30)

# Calligraphic Split-Brush Tail Plume (毛笔飞白火焰尾)
tail_end = spine[-1]
t_end_dir = tangents[-1]
n_end_dir = normals[-1]
for k in range(-3, 4):
    ang = k * 0.21
    ca, sa = math.cos(ang), math.sin(ang)
    d_vec = np.array([t_end_dir[0]*ca - t_end_dir[1]*sa, t_end_dir[0]*sa + t_end_dir[1]*ca])
    q1 = tail_end + d_vec * 48 + n_end_dir * (k * 9)
    q2 = q1 + d_vec * 64 + n_end_dir * (k * 14 - 12)
    brush_stroke([tail_end, q1, q2], max(2.0, 6.5 - abs(k)), 0.8,
                 (20, 23, 29) if abs(k) <= 1 else (68, 74, 82), 235, 45, dry_split=True)

# 3. Four Powerful Eagle-Taloned Dragon Limbs (爪似鹰、掌似虎 — Song/Ming 4-5 claw muscular limbs!)
def draw_dragon_limb(shoulder_idx, dx1, dy1, dx2, dy2, claw_dir_x, claw_dir_y, scale=1.0):
    sh = spine[shoulder_idx] - normals[shoulder_idx] * (body_radius(shoulder_idx / N) * 0.35)
    elbow = sh + np.array([dx1, dy1]) * scale
    wrist = elbow + np.array([dx2, dy2]) * scale
    # Muscular upper & lower arm with dark ink contour and mid-ink shading
    brush_stroke([sh, (sh + elbow) * 0.5 + np.array([0, -8 * scale]), elbow], 24 * scale, 17 * scale, (32, 36, 43), 250, 245)
    brush_stroke([sh, elbow], 15 * scale, 10 * scale, (92, 98, 108), 220, 210)
    brush_stroke([elbow, wrist], 16 * scale, 11 * scale, (26, 30, 36), 250, 248)
    brush_stroke([elbow, wrist], 9 * scale, 6 * scale, (110, 116, 126), 215, 210)
    # Swirling flame/cloud hair tufts at the elbow (肘毛火焰披拂)
    for f_i in range(4):
        f1 = elbow + np.array([28 + f_i * 8, -6 + f_i * 11]) * scale
        f2 = f1 + np.array([34 + f_i * 6, -14 + f_i * 9]) * scale
        brush_stroke([elbow, f1, f2], (5.5 - f_i) * scale, 0.9, (34, 38, 45), 225, 55, dry_split=True)
    # Tiger palm & 4 razor-sharp curved eagle talons (鹰爪虎掌 — 3 forward spread + 1 opposing thumb talon)
    c_fwd = np.array([claw_dir_x, claw_dir_y], dtype=np.float64)
    c_fwd /= np.linalg.norm(c_fwd)
    palm = wrist + c_fwd * (14 * scale)
    brush_stroke([wrist, palm], 13 * scale, 11 * scale, (36, 40, 48), 250, 245)
    for ang_deg, length in [(-42, 42), (-12, 48), (20, 44), (118, 34)]:
        rad = math.radians(ang_deg)
        ca, sa = math.cos(rad), math.sin(rad)
        d = np.array([c_fwd[0]*ca - c_fwd[1]*sa, c_fwd[0]*sa + c_fwd[1]*ca])
        knuckle = palm + d * (length * 0.58 * scale)
        # Hook downward fiercely at the talon tip
        hook = np.array([-d[1] * 0.45, abs(d[0]) * 0.55 + 0.35])
        tip = knuckle + (d * 0.52 + hook * 0.48) * (length * 0.55 * scale)
        brush_stroke([palm, knuckle], 6.5 * scale, 4.2 * scale, (24, 28, 34), 250, 248)
        # Sharp ivory-ink talon nail outlined in burnt ink
        brush_stroke([knuckle, tip], 4.4 * scale, 1.0, (16, 18, 22), 255, 245)
        brush_stroke([knuckle, (knuckle + tip) * 0.55], 2.2 * scale, 0.8, (235, 232, 222), 230, 140)

# Fore-right limb reaching out powerfully toward the glowing Dragon Pearl!
draw_dragon_limb(int(N * 0.16), -88, 72, -96, 26, -1.0, 0.15, scale=1.02)
# Fore-left limb raised higher on the far side
draw_dragon_limb(int(N * 0.21), -65, -52, -74, 18, -1.0, -0.18, scale=0.84)
# Hind-right limb bracing against the rising cloud surge
draw_dragon_limb(int(N * 0.62), -64, 78, -72, 34, -0.9, 0.42, scale=0.94)
# Hind-left limb trailing in mist
draw_dragon_limb(int(N * 0.67), 52, 68, -48, 42, -0.7, 0.55, scale=0.78)

# 4. Authentic Traditional Chinese Loong Head (头似驼、角似鹿、耳似牛、焦墨点睛、长须飞扬)
# Facing LEFT-DOWNWARD toward the pearl at (225, 470), anchored at neck = spine[0] = (495, 425)
hx, hy = spine[0]

# Flowing Mane & Cheek Beard Plumes (龙鬃与龙髯 — radiating sweeping ink strokes framing the jaw & neck)
for m in range(13):
    ang = math.radians(-68 + m * 12)
    rx = hx - 15 + math.cos(ang) * 24
    ry = hy - 8 + math.sin(ang) * 34
    p1 = (rx + 58 + abs(m - 6) * 4, ry + math.sin(ang) * 38 - 12)
    p2 = (p1[0] + 66, p1[1] + math.sin(ang) * 44 - 8)
    col = (20, 23, 29) if m % 2 == 0 else (64, 70, 79)
    brush_stroke([(rx, ry), p1, p2], 9.0 - abs(m - 6) * 0.45, 1.0, col, 240, 45, dry_split=True)

# Pair of Majestic Branched Stag Antlers (角似鹿 — rising upward & sweeping back like Chen Rong's Nine Dragons!)
# Far antler
brush_stroke([(hx - 48, hy - 42), (hx - 12, hy - 118), (hx + 58, hy - 178), (hx + 132, hy - 196)],
             11.5, 3.2, (42, 47, 55), 245, 205, dry_split=True)
brush_stroke([(hx - 14, hy - 110), (hx - 6, hy - 168)], 7.5, 2.2, (48, 53, 62), 235, 190)
brush_stroke([(hx + 42, hy - 164), (hx + 62, hy - 216)], 6.5, 2.0, (48, 53, 62), 235, 190)
# Near antler (bold pine-soot ink)
brush_stroke([(hx - 30, hy - 38), (hx + 14, hy - 108), (hx + 94, hy - 160), (hx + 174, hy - 172)],
             14.5, 3.8, (14, 17, 22), 255, 230, dry_split=True)
brush_stroke([(hx + 10, hy - 100), (hx + 24, hy - 164)], 8.8, 2.5, (18, 21, 27), 252, 215)
brush_stroke([(hx + 76, hy - 146), (hx + 104, hy - 202)], 7.6, 2.2, (18, 21, 27), 252, 215)

# Ox Ears (耳似牛 — swept back beneath the antlers)
brush_stroke([(hx - 8, hy - 22), (hx + 46, hy - 62), (hx + 84, hy - 52)], 12.0, 2.6, (26, 30, 37), 250, 215)
brush_stroke([(hx + 2, hy - 20), (hx + 56, hy - 50)], 5.5, 1.6, (165, 168, 172), 215, 150)

# Sculpted Camel Cranium, High Rounded Forehead (天庭饱满), Long Bridge of Snout, and Ruyi Nose Tip (如意肉鼻)
upper_skull_poly = [
    P(hx + 22, hy - 28),
    P(hx - 24, hy - 62),   # Prominent high domed forehead brow (天庭饱满隆起!)
    P(hx - 68, hy - 58),   # Strong orbital ridge
    P(hx - 98, hy - 26),   # Distinct concave bridge stop between brow & snout!
    P(hx - 156, hy - 22),  # Long noble camel-like upper snout
    P(hx - 186, hy - 44),  # Bold upturned Ruyi fleshy nose flare
    P(hx - 198, hy - 16),  # Nose tip
    P(hx - 172, hy + 10),  # Upper lip front
    P(hx - 82, hy + 12),   # Cheek / mouth corner
    P(hx + 12, hy + 16),   # Jaw hinge
]
draw.polygon(upper_skull_poly, fill=(44, 49, 58, 254))
# Highlight wash on domed brow & snout bridge
draw.polygon([P(hx - 16, hy - 52), P(hx - 62, hy - 50), P(hx - 150, hy - 16), P(hx - 75, hy - 4)],
             fill=(124, 130, 140, 220))

# Noble Open Chanting Lower Jaw (吐纳云气之龙颔 — dignified open mouth like Chen Rong's Cloud Dragon)
lower_jaw_poly = [
    P(hx + 4, hy + 14),
    P(hx - 72, hy + 16),
    P(hx - 150, hy + 52),  # Extended sculpted lower mandible
    P(hx - 160, hy + 66),  # Chin tip
    P(hx - 124, hy + 72),  # Lower chin curve
    P(hx - 48, hy + 44),
    P(hx + 14, hy + 30),
]
draw.polygon(lower_jaw_poly, fill=(56, 62, 72, 252))
# Pale Xuan-jade underside of jaw & subtle tongue wash inside mouth
brush_stroke([(hx - 75, hy + 20), (hx - 134, hy + 38)], 9.5, 3.5, (132, 92, 90), 195, 140)
brush_stroke([(hx - 152, hy + 64), (hx - 88, hy + 58), (hx - 24, hy + 32)], 8.0, 4.5, (218, 215, 206), 235, 195)

# Crisp Calligraphic Burnt-Ink Outlines of Snout, Ruyi Nose Scroll, Upper Lip & Lower Jaw (铁线中锋勾勒龙首)
brush_stroke([(hx + 16, hy - 30), (hx - 28, hy - 64), (hx - 68, hy - 58), (hx - 98, hy - 26),
              (hx - 158, hy - 23), (hx - 188, hy - 46), (hx - 200, hy - 16), (hx - 172, hy + 10)],
             5.8, 4.2, (12, 14, 18), 255, 252)
# Curled Ruyi nostril scroll
brush_stroke([(hx - 182, hy - 30), (hx - 166, hy - 38), (hx - 158, hy - 20)], 4.2, 2.4, (12, 14, 18), 255, 245)
# Upper lip wave & mouth cleft
brush_stroke([(hx - 174, hy + 10), (hx - 124, hy + 6), (hx - 70, hy + 14), (hx - 26, hy + 10)],
             5.0, 3.6, (12, 14, 18), 255, 248)
# Subtle traditional teeth hints along upper & lower jaw
for tx_off, ty_off, sz in [(-158, 13, 8), (-140, 11, 6), (-120, 11, 5), (-146, 48, -7)]:
    brush_stroke([(hx + tx_off, hy + ty_off), (hx + tx_off - 3, hy + ty_off + sz)], 3.5, 1.2, (244, 241, 232), 245, 215)
# Lower jaw burnt-ink contour & flowing chin beard tuft
brush_stroke([(hx - 68, hy + 16), (hx - 152, hy + 54), (hx - 160, hy + 67), (hx - 118, hy + 71), (hx - 34, hy + 38)],
             5.0, 3.6, (14, 17, 22), 255, 245)
for cb in range(5):
    brush_stroke([(hx - 148 + cb * 11, hy + 68), (hx - 124 + cb * 17, hy + 104 + cb * 6),
                  (hx - 78 + cb * 23, hy + 128 + cb * 5)],
                 5.0 - cb * 0.5, 0.9, (20, 23, 30), 240, 55, dry_split=True)

# "Dotting the Eyes" (画龙点睛 — Chen Rong burnt-ink pupil inside luminous Xuan-white eye under fierce flame brow!)
ex, ey = hx - 62, hy - 30
draw.ellipse([P(ex - 16, ey - 11), P(ex + 16, ey + 11)], fill=(252, 249, 240, 255), outline=(12, 14, 18, 255), width=5)
draw.ellipse([P(ex - 10, ey - 8), P(ex + 5, ey + 8)], fill=(8, 10, 14, 255))
draw.ellipse([P(ex - 7, ey - 5), P(ex - 2, ey)], fill=(255, 253, 246, 255))
# Sweeping Flame Eyebrow (火焰剑眉)
brush_stroke([(ex - 18, ey - 10), (ex + 4, ey - 28), (ex + 48, ey - 52), (ex + 92, ey - 60)],
             7.5, 1.4, (10, 12, 16), 255, 75, dry_split=True)

# Two Long Billowing Calligraphic Dragon Whiskers (迎风飞扬双龙须 — sweeping grand S-curves!)
brush_stroke([(hx - 170, hy - 8), (hx - 242, hy - 62), (hx - 335, hy - 44), (hx - 418, hy - 98), (hx - 468, hy - 148)],
             5.8, 1.1, (14, 17, 22), 255, 85, dry_split=True)
brush_stroke([(hx - 164, hy + 4), (hx - 216, hy + 48), (hx - 300, hy + 96), (hx - 388, hy + 72), (hx - 446, hy + 24)],
             5.2, 1.0, (24, 28, 35), 248, 80, dry_split=True)

# Downsample supersampled ink dragon cleanly onto canvas
dragon_rgba = dragon_layer.resize((W, H), Image.Resampling.LANCZOS)
canvas.alpha_composite(dragon_rgba)

# 5. "Splash Ink into Clouds, Spray Water into Mist" (泼墨成云，噀水成雾 — Foreground Cloud Veils!)
# Veiling the lower troughs of the coils (around x=980..1220 and x=1600..1760) creates authentic Chinese
# painting depth ("神龙见首不见尾，云雾掩映")!
fg_mist = np.zeros((H, W, 4), dtype=np.float32)
for cx, cy, rx, ry, strength in [
    (1075, 565, 240, 115, 0.94),  # Dense cloud bank veiling the first lower coil trough
    (1660, 505, 185, 95, 0.86),   # Cloud bank veiling the rear coil trough
    (740, 485, 175, 75, 0.52),    # Wispy mist drifting beneath chest
    (1360, 435, 160, 70, 0.45),   # Wispy mist drifting across mid-body
    (310, 560, 190, 85, 0.68),    # Swirling cloud eddy beneath the Dragon Pearl
]:
    d2 = ((xx - cx) / rx) ** 2 + ((yy - cy) / ry) ** 2
    puff = np.exp(-d2 * 1.45) * np.clip(0.62 + 0.48 * cloud_field + 0.25 * mist_field, 0.0, 1.0)
    a = np.clip(puff * strength, 0.0, 0.95)
    # Mix warm Xuan white cloud tops with soft sumi-grey cloud shadows
    shade = np.clip(0.82 + 0.16 * mist_field, 0.62, 0.97)
    fg_mist[..., 0] = np.maximum(fg_mist[..., 0], shade * 0.99)
    fg_mist[..., 1] = np.maximum(fg_mist[..., 1], shade * 0.98)
    fg_mist[..., 2] = np.maximum(fg_mist[..., 2], shade * 0.95)
    fg_mist[..., 3] = 1.0 - (1.0 - fg_mist[..., 3]) * (1.0 - a)

mist_img = Image.fromarray((np.clip(fg_mist, 0, 1) * 255).astype(np.uint8), mode="RGBA").filter(ImageFilter.GaussianBlur(6))
canvas.alpha_composite(mist_img)

# 6. Luminous Ink-Haloed Dragon Pearl (戏珠龙图 · 骊珠明月) & Traditional Cinnabar Artist Seal (朱砂印章)
pearl_layer = Image.new("RGBA", (W, H), (0, 0, 0, 0))
pdraw = ImageDraw.Draw(pearl_layer)
px, py = 235, 468
for rad, alp in [(82, 38), (62, 72), (44, 145), (30, 235), (20, 255)]:
    pdraw.ellipse([px - rad, py - rad, px + rad, py + rad], fill=(252, 249, 240, alp))
# Swirling sumi-ink energy rings around the pearl
pdraw.arc([px - 52, py - 52, px + 52, py + 52], start=25, end=235, fill=(24, 28, 34, 215), width=5)
pdraw.arc([px - 66, py - 66, px + 66, py + 66], start=195, end=350, fill=(68, 74, 84, 170), width=3)

# Classic Cinnabar Square Seal (朱砂方印「所翁墨龙 / 十年」) in upper-left margin of the handscroll
sx, sy, sw = 128, 148, 84
pdraw.rectangle([sx, sy, sx + sw, sy + sw], fill=(192, 52, 42, 232))
pdraw.rectangle([sx + 6, sy + 6, sx + sw - 6, sy + sw - 6], outline=(245, 240, 228, 235), width=3)
# Seal-script geometric strokes inside the stamp
for x0, y0, x1, y1 in [
    (sx+26, sy+18, sx+26, sy+66), (sx+16, sy+38, sx+38, sy+38),
    (sx+48, sy+20, sx+68, sy+20), (sx+48, sy+42, sx+68, sy+42), (sx+48, sy+64, sx+68, sy+64),
    (sx+58, sy+20, sx+58, sy+64),
]:
    pdraw.line([(x0, y0), (x1, y1)], fill=(245, 240, 228, 235), width=4)

canvas.alpha_composite(pearl_layer)

# 7. Feathered Xuan-paper scroll alpha edge so the painting dissolves seamlessly into the sky & mist!
out_arr = np.asarray(canvas, dtype=np.float32)
edge_x = np.minimum(np.clip(nx / 0.08, 0, 1), np.clip((1.0 - nx) / 0.08, 0, 1))
edge_y = np.minimum(np.clip(ny / 0.10, 0, 1), np.clip((1.0 - ny) / 0.14, 0, 1))
feather = np.power(edge_x * edge_y, 0.75)
# Soft cloud-shaped organic alpha border
organic = np.clip(feather * (1.08 + 0.16 * mist_field), 0.0, 1.0)
out_arr[..., 3] = organic * 255.0

final_im = Image.fromarray(out_arr.astype(np.uint8), mode="RGBA")
final_im.save("Assets/Levels/Tenfold/LoongScroll.png")

# Save a 900px RGB preview on Xuan background in scratch for visual audit right now
preview = Image.new("RGB", (W, H), (244, 241, 232))
preview.paste(final_im, (0, 0), final_im)
preview.resize((900, 450), Image.Resampling.LANCZOS).save(
    "/home/meny/.gemini/antigravity-cli/brain/c26e0009-1cdc-4490-bf07-5f89ddb99fca/scratch/loong_scroll_preview.jpg",
    quality=92
)
print("Generated Assets/Levels/Tenfold/LoongScroll.png (2048x1024) and scratch preview.")
