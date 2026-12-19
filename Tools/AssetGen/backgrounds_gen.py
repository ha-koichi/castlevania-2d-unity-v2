# -*- coding: utf-8 -*-
"""
Unity 2D悪魔城風ゲーム用アセット手続き生成（背景・タイル・装飾担当）

実行: python3 gen.py  -> 同フォルダに PNG 群と contact_sheet.png を出力

== C# (Unity) 移植メモ ==
- 本スクリプトは PIL (Python) プロトタイプ。描画は矩形・楕円・線・多角形・
  グラデーション・seed付き乱数・ドット単位の陰影のみで構成し、
  Unity の Texture2D.SetPixel / SetPixels で再現できる形にしてある。
- 座標系の注意: PIL は左上原点・Y下向き。Unity Texture2D は左下原点・Y上向き。
  移植時は y_unity = height - 1 - y_pil と Y 反転すること
  （反転しないと上下逆さまになる。月や塔が地面から生える）。
- PIL の ImageDraw.ellipse/rectangle は両端含む inclusive 座標。
  C# で矩形を塗る場合は x0<=x<x1 の半開区間に直すと 1px ずれるので注意。
- 色は RGBA 0-255。Unity Color は 0-1 float なので /255f する。
  透過レイヤーは alpha=0 の画素をそのまま SetPixel し、
  TextureFormat.RGBA32 + FilterMode.Point（背景は Bilinear でも可）で使う。
- 乱数は random.Random(seed) 固定 seed。C# では System.Random(seed) か
  自前 LCG に置き換える（系列は一致しないが、見た目の再現性は seed 固定で足りる）。
- 左右タイル可能性: 背景レイヤーは wrap 描画（x-W, x, x+W の3回描画）で
  端をまたぐ図形を反対側にも描いている。C# 移植時も同じく
  「描画X座標を mod width で折り返す」か3回描画すること。
- タイル/装飾のドット感は、32x32 を直接ドット単位で描き、
  色パレットを絞ることで出している（縮小ではない）。
- 生成後は texture.Apply() を忘れずに。Sprite.Create の pivot は (0.5,0.5)、
  pixelsPerUnit はタイル 32 前提。
"""
import math
import os
import random

from PIL import Image, ImageDraw, ImageFilter

OUT = os.path.dirname(os.path.abspath(__file__))

# ---- パレット（暗い紺・青灰の石・金色の光・赤アクセント・輪郭はほぼ黒）----
INK = (8, 8, 18, 255)
SKY_TOP = (6, 8, 32)
SKY_MID = (16, 20, 56)
SKY_LOW = (38, 42, 84)
MOON = (238, 232, 200, 255)
MOON_SHADE = (205, 198, 168, 255)
CASTLE = (18, 20, 40, 255)
CASTLE_EDGE = (34, 38, 68, 255)
WINDOW_LIT = (255, 190, 80, 255)
WINDOW_HOT = (255, 230, 160, 255)
STONE = (92, 102, 128, 255)
STONE_DARK = (52, 60, 84, 255)
STONE_LIGHT = (132, 144, 172, 255)
STONE_DEEP = (34, 40, 62, 255)
GOLD = (232, 176, 64, 255)
RED = (150, 28, 38, 255)
RED_DARK = (96, 16, 26, 255)
BLUE_BANNER = (36, 52, 120, 255)
WOOD = (96, 62, 36, 255)
WOOD_DARK = (60, 38, 22, 255)
IRON = (34, 38, 58, 255)


def lerp(a, b, t):
    return tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(len(a)))


def save(img, name):
    img.save(os.path.join(OUT, name))
    return name


def wrap_draw(img, fn):
    """左右タイル可能にするため、描画関数を x-W, x, x+W で呼ぶ"""
    w = img.width
    d = ImageDraw.Draw(img, "RGBA")
    for ox in (-w, 0, w):
        fn(d, ox)
    return img


# ================= 背景レイヤー 960x320 =================

def bg_sky():
    W, H = 960, 320
    img = Image.new("RGBA", (W, H))
    px = img.load()
    for y in range(H):
        t = y / (H - 1)
        if t < 0.55:
            c = lerp(SKY_TOP, SKY_MID, t / 0.55)
        else:
            c = lerp(SKY_MID, SKY_LOW, (t - 0.55) / 0.45)
        for x in range(W):
            px[x, y] = c + (255,)
    rng = random.Random(1101)
    # 星（wrap描画で継ぎ目なし）
    stars = [(rng.randrange(W), rng.randrange(0, 230), rng.choice([1, 1, 1, 2]),
              rng.randrange(90, 256)) for _ in range(260)]

    def draw_stars(d, ox):
        for x, y, s, a in stars:
            d.rectangle([x + ox, y, x + ox + s - 1, y + s - 1],
                        fill=(230, 235, 255, a))
            if s == 2:  # 大きい星は十字のきらめき
                d.point((x + ox - 1, y), fill=(200, 210, 255, a // 2))
                d.point((x + ox + 2, y), fill=(200, 210, 255, a // 2))
                d.point((x + ox, y - 1), fill=(200, 210, 255, a // 2))
                d.point((x + ox, y + 2), fill=(200, 210, 255, a // 2))
    wrap_draw(img, draw_stars)

    # 満月（端にかからない位置。タイル時は等間隔に繰り返す）
    moon = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    md = ImageDraw.Draw(moon)
    cx, cy, r = 730, 92, 52
    for rr in range(r + 40, r, -4):  # ハロー（細かい段階で輪郭を消す）
        a = int(46 * (1 - (rr - r) / 44))
        md.ellipse([cx - rr, cy - rr, cx + rr, cy + rr], fill=(220, 220, 190, a))
    md.ellipse([cx - r, cy - r, cx + r, cy + r], fill=MOON)
    rng_m = random.Random(77)
    for _ in range(16):  # クレーター
        ang = rng_m.uniform(0, math.tau)
        dist = rng_m.uniform(0, r * 0.78)
        mx, my = cx + math.cos(ang) * dist, cy + math.sin(ang) * dist
        mr = rng_m.uniform(3, 10)
        md.ellipse([mx - mr, my - mr * 0.8, mx + mr, my + mr * 0.8],
                   fill=MOON_SHADE)
    # 右下を少し陰らせて球体感
    shade = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    sd = ImageDraw.Draw(shade)
    sd.ellipse([cx - r + 26, cy - r + 18, cx + r + 26, cy + r + 18],
               fill=(120, 120, 150, 70))
    mask = Image.new("L", (W, H), 0)
    ImageDraw.Draw(mask).ellipse([cx - r, cy - r, cx + r, cy + r], fill=255)
    moon.alpha_composite(Image.composite(shade, Image.new("RGBA", (W, H)), mask))
    img.alpha_composite(moon.filter(ImageFilter.GaussianBlur(2)))

    # 薄雲（横長の楕円を重ねてぼかす。wrapで継ぎ目なし）
    clouds = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rng_c = random.Random(2202)
    blobs = []
    for _ in range(26):
        blobs.append((rng_c.randrange(W), rng_c.randrange(30, 250),
                      rng_c.randrange(70, 190), rng_c.randrange(10, 26),
                      rng_c.randrange(14, 40)))

    def draw_clouds(d, ox):
        for x, y, w, h, a in blobs:
            d.ellipse([x + ox - w // 2, y - h // 2, x + ox + w // 2, y + h // 2],
                      fill=(150, 160, 205, a))
    wrap_draw(clouds, draw_clouds)
    clouds = clouds.filter(ImageFilter.GaussianBlur(9))
    img.alpha_composite(clouds)
    return save(img, "bg_sky.png")


def _tower(d, x, base_y, w, top_y, rng, roof_h=58):
    """尖塔付きの塔。窓は暖色に光る"""
    d.rectangle([x, top_y, x + w, base_y], fill=CASTLE)
    d.rectangle([x, top_y, x + 3, base_y], fill=CASTLE_EDGE)  # 左縁ハイライト
    # 尖った屋根
    d.polygon([(x - 3, top_y + 2), (x + w + 3, top_y + 2),
               (x + w // 2, top_y - roof_h)], fill=(12, 13, 30, 255))
    # 両脇の小尖塔
    for sx in (x + 2, x + w - 10):
        d.rectangle([sx, top_y - 14, sx + 8, top_y + 2], fill=CASTLE)
        d.polygon([(sx - 2, top_y - 13), (sx + 10, top_y - 13),
                   (sx + 4, top_y - 34)], fill=(12, 13, 30, 255))
    d.line([x + w // 2, top_y - roof_h, x + w // 2, top_y - roof_h - 12],
           fill=CASTLE_EDGE, width=2)
    d.polygon([(x + w // 2, top_y - roof_h - 12),
               (x + w // 2 + 13, top_y - roof_h - 8),
               (x + w // 2, top_y - roof_h - 4)], fill=RED)  # 旗
    # 窓
    cols = max(1, w // 26)
    for i in range(cols):
        wx = x + 9 + i * 26
        wy = top_y + 22
        while wy < base_y - 26:
            if rng.random() < 0.45:
                d.rectangle([wx, wy, wx + 7, wy + 12], fill=WINDOW_LIT)
                d.polygon([(wx, wy), (wx + 7, wy), (wx + 3, wy - 5)],
                          fill=WINDOW_LIT)
                d.rectangle([wx + 2, wy + 3, wx + 4, wy + 8], fill=WINDOW_HOT)
            else:
                d.rectangle([wx, wy, wx + 7, wy + 12], fill=(26, 30, 54, 255))
            wy += rng.choice([44, 54, 64])


def bg_castle():
    W, H = 960, 320
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    base_y = H  # 下端まで
    rng = random.Random(3303)
    # 塔の配置（x, 幅, 頂上y）。端の塔はwrapで反対側にも出る
    towers = [(-30, 84, 168), (86, 56, 214), (176, 104, 128), (322, 62, 196),
              (418, 88, 150), (540, 54, 222), (626, 112, 112), (782, 66, 186),
              (880, 96, 160)]
    # 窓の乱数は塔ごとに固定seedにしてwrap描画で一致させる
    def draw(d, ox):
        # 城壁（下部を横断。凹凸=狭間）
        wall_y = 258
        d.rectangle([ox, wall_y, ox + W, base_y], fill=CASTLE)
        for bx in range(0, W, 36):
            d.rectangle([ox + bx, wall_y - 12, ox + bx + 20, wall_y],
                        fill=CASTLE)
        for i, (x, w, top) in enumerate(towers):
            _tower(d, x + ox, base_y, w, top, random.Random(900 + i))
        # 城壁の窓
        rng_w = random.Random(4242)
        for wx in range(24, W, 64):
            if rng_w.random() < 0.7:
                d.rectangle([ox + wx, 282, ox + wx + 6, 294], fill=WINDOW_LIT)
    wrap_draw(img, draw)

    # 霧（下部に横長のぼかし帯）
    fog = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    rng_f = random.Random(5505)
    blobs = [(rng_f.randrange(W), rng_f.randrange(238, 316),
              rng_f.randrange(120, 280), rng_f.randrange(16, 34),
              rng_f.randrange(26, 58)) for _ in range(22)]

    def draw_fog(d, ox):
        for x, y, w, h, a in blobs:
            d.ellipse([x + ox - w // 2, y - h // 2, x + ox + w // 2, y + h // 2],
                      fill=(165, 175, 215, a))
    wrap_draw(fog, draw_fog)
    fog = fog.filter(ImageFilter.GaussianBlur(10))
    img.alpha_composite(fog)
    return save(img, "bg_castle.png")


def bg_pillars():
    W, H = 960, 320
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    step = 160  # 柱の間隔。960/160=6本で割り切れる=継ぎ目なし

    def draw(d, ox):
        # 上部の梁（エンタブラチュア）
        d.rectangle([ox, 18, ox + W, 44], fill=STONE_DEEP)
        d.rectangle([ox, 18, ox + W, 23], fill=STONE)
        d.rectangle([ox, 40, ox + W, 44], fill=INK)
        # 下部の基壇
        d.rectangle([ox, 292, ox + W, H], fill=STONE_DEEP)
        d.rectangle([ox, 292, ox + W, 297], fill=STONE)
        for i in range(W // step + 1):
            cx = ox + i * step
            # アーチ窓（柱と柱の間、暖色に光る）
            wx0, wx1 = cx + 44, cx + step - 44
            wy0, wy1 = 78, 268
            d.rectangle([wx0, wy0 + 30, wx1, wy1], fill=(70, 44, 22, 255))
            d.pieslice([wx0, wy0, wx1, wy0 + 60], 180, 360,
                       fill=(70, 44, 22, 255))
            # 窓の内側グラデーション風の明るい芯
            d.rectangle([wx0 + 8, wy0 + 38, wx1 - 8, wy1 - 6],
                        fill=(196, 116, 40, 255))
            d.pieslice([wx0 + 8, wy0 + 8, wx1 - 8, wy0 + 68], 180, 360,
                       fill=(196, 116, 40, 255))
            d.rectangle([wx0 + 24, wy0 + 60, wx1 - 24, wy1 - 18],
                        fill=(232, 152, 62, 255))
            d.pieslice([wx0 + 24, wy0 + 30, wx1 - 24, wy0 + 82], 180, 360,
                       fill=(232, 152, 62, 255))
            # 窓枠と桟
            d.rectangle([wx0 - 4, wy0 + 30, wx0, wy1], fill=STONE_DARK)
            d.rectangle([wx1, wy0 + 30, wx1 + 4, wy1], fill=STONE_DARK)
            mid = (wx0 + wx1) // 2
            d.rectangle([mid - 2, wy0 + 16, mid + 2, wy1], fill=STONE_DEEP)
            d.rectangle([wx0, 168, wx1, 173], fill=STONE_DEEP)
            # 石柱（縦溝=フルーティング）
            px0, px1 = cx - 24, cx + 24
            d.rectangle([px0, 44, px1, 292], fill=STONE_DARK)
            d.rectangle([px0, 44, px0 + 7, 292], fill=STONE)       # 左ハイライト
            d.rectangle([px1 - 8, 44, px1, 292], fill=STONE_DEEP)  # 右影
            for gx in range(px0 + 12, px1 - 8, 9):                  # 縦溝
                d.line([gx, 58, gx, 278], fill=STONE_DEEP, width=2)
            # 柱頭・柱基
            d.rectangle([px0 - 8, 44, px1 + 8, 60], fill=STONE)
            d.rectangle([px0 - 8, 56, px1 + 8, 60], fill=INK)
            d.rectangle([px0 - 8, 274, px1 + 8, 292], fill=STONE)
            d.rectangle([px0 - 8, 274, px1 + 8, 278], fill=STONE_LIGHT)
    wrap_draw(img, draw)
    return save(img, "bg_pillars.png")


def bg_fence():
    W, H = 960, 320
    img = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    ground_y = 296
    rng = random.Random(6606)
    # 墓石（x, 高さ, 傾き）wrapで継ぎ目なし
    graves = [(70, 44, -3), (238, 34, 2), (402, 50, 0), (566, 36, -2),
              (716, 46, 3), (884, 38, -1)]
    trees = [150, 486, 812]

    def draw(d, ox):
        # 地面シルエット
        d.rectangle([ox, ground_y, ox + W, H], fill=(10, 11, 24, 255))
        for gx in range(0, W, 48):  # 地面の凹凸
            d.ellipse([ox + gx - 14, ground_y - 6, ox + gx + 34, ground_y + 8],
                      fill=(10, 11, 24, 255))
        # 鉄柵: 横棒2本
        for ry in (246, 272):
            d.rectangle([ox, ry, ox + W, ry + 4], fill=IRON)
        # 縦棒（槍先付き）32px間隔
        for fx in range(0, W, 32):
            x = ox + fx + 14
            d.rectangle([x, 232, x + 4, ground_y], fill=IRON)
            d.polygon([(x - 2, 234), (x + 6, 234), (x + 2, 218)], fill=IRON)
        # 太い支柱（160px間隔、球飾り付き）
        for fx in range(0, W, 160):
            x = ox + fx
            d.rectangle([x - 5, 224, x + 5, ground_y], fill=(26, 30, 50, 255))
            d.ellipse([x - 8, 206, x + 8, 222], fill=(26, 30, 50, 255))
            d.rectangle([x - 5, 224, x - 2, ground_y], fill=(44, 50, 78, 255))
        # 墓石
        for gx, gh, tilt in graves:
            x = ox + gx
            top = ground_y - gh
            d.polygon([(x - 15 + tilt, ground_y), (x - 15, top + 12),
                       (x - 8, top), (x + 8, top), (x + 15, top + 12),
                       (x + 15 + tilt, ground_y)], fill=(38, 44, 70, 255))
            d.line([x - 13, top + 14, x - 13 + tilt, ground_y - 4],
                   fill=(58, 66, 96, 255), width=2)
            d.line([x - 6, top + 16, x + 6, top + 16], fill=(58, 66, 96, 255),
                   width=2)
            d.line([x, top + 10, x, top + 24], fill=(58, 66, 96, 255), width=2)
        # 枯れ木（枝は再帰的に細く）
        for tx in trees:
            _branch(d, ox + tx, ground_y, -90, 64, 7, random.Random(tx))
    wrap_draw(img, draw)
    return save(img, "bg_fence.png")


def _branch(d, x, y, angle_deg, length, width, rng):
    if length < 9 or width < 1:
        return
    ang = math.radians(angle_deg)
    x2 = x + math.cos(ang) * length
    y2 = y + math.sin(ang) * length
    d.line([x, y, x2, y2], fill=(12, 13, 28, 255), width=max(1, int(width)))
    n = 2 if rng.random() < 0.8 else 3
    for _ in range(n):
        _branch(d, x2, y2, angle_deg + rng.uniform(-38, 38),
                length * rng.uniform(0.62, 0.78), width - 1.6, rng)


# ================= タイル 32x32 =================

def _noise(d, rng, colors, density=0.16, box=(0, 0, 32, 32)):
    x0, y0, x1, y1 = box
    for y in range(y0, y1):
        for x in range(x0, x1):
            if rng.random() < density:
                d.point((x, y), fill=rng.choice(colors))


def tile_stone_top():
    img = Image.new("RGBA", (32, 32), STONE_DARK)
    d = ImageDraw.Draw(img)
    rng = random.Random(101)
    d.rectangle([0, 0, 31, 7], fill=STONE_LIGHT)       # 上面（明るい縁）
    d.rectangle([0, 0, 31, 2], fill=(168, 180, 205, 255))
    d.rectangle([0, 7, 31, 8], fill=INK)
    # 石ブロックの目地（上下左右タイル可能に）
    d.line([0, 20, 31, 20], fill=STONE_DEEP, width=2)
    d.line([15, 9, 15, 20], fill=STONE_DEEP, width=2)
    d.line([7, 21, 7, 31], fill=STONE_DEEP, width=2)
    d.line([23, 21, 23, 31], fill=STONE_DEEP, width=2)
    _noise(d, rng, [STONE, STONE_DEEP, (70, 80, 108, 255)])
    d.rectangle([0, 30, 31, 31], fill=STONE_DEEP)
    return save(img, "tile_stone_top.png")


def tile_stone():
    img = Image.new("RGBA", (32, 32), STONE_DARK)
    d = ImageDraw.Draw(img)
    rng = random.Random(202)
    # 2段のブロック、目地は端でつながる配置
    d.line([0, 15, 31, 15], fill=STONE_DEEP, width=2)
    d.line([15, 0, 15, 15], fill=STONE_DEEP, width=2)
    d.line([7, 16, 7, 31], fill=STONE_DEEP, width=2)
    d.line([23, 16, 23, 31], fill=STONE_DEEP, width=2)
    d.line([0, 1, 31, 1], fill=STONE)  # 上段のハイライト
    _noise(d, rng, [STONE, STONE_DEEP, (70, 80, 108, 255)], 0.2)
    # ひび
    d.line([20, 4, 23, 8, 21, 12], fill=INK, width=1)
    return save(img, "tile_stone.png")


def tile_brick_dark():
    img = Image.new("RGBA", (32, 32), (30, 34, 56, 255))
    d = ImageDraw.Draw(img)
    rng = random.Random(303)
    bh = 8  # レンガ高さ。32/8=4段
    for row in range(4):
        y = row * bh
        offset = 0 if row % 2 == 0 else 8
        for bx in range(-1, 3):
            x = bx * 16 + offset
            tone = rng.choice([(44, 50, 78, 255), (50, 56, 86, 255),
                               (38, 44, 70, 255)])
            d.rectangle([x + 1, y + 1, x + 14, y + bh - 2], fill=tone)
            d.line([x + 1, y + 1, x + 14, y + 1], fill=(74, 84, 118, 255))
    _noise(d, rng, [(24, 28, 48, 255), (64, 72, 104, 255)], 0.1)
    return save(img, "tile_brick_dark.png")


def tile_marble():
    img = Image.new("RGBA", (32, 32), (138, 148, 174, 255))
    d = ImageDraw.Draw(img)
    rng = random.Random(404)
    # 大理石の脈（左右端で高さが合うよう周期関数で描く）
    for phase, amp, col in [(0.0, 5, (120, 130, 158, 255)),
                            (2.1, 8, (140, 150, 178, 255)),
                            (4.0, 4, (104, 114, 144, 255))]:
        pts = []
        for x in range(33):
            y = 16 + amp * math.sin(x / 32 * math.tau + phase) \
                + 2 * math.sin(x / 32 * math.tau * 3 + phase)
            pts.append((x, y))
        d.line(pts, fill=col, width=1)
    d.rectangle([0, 0, 31, 0], fill=(176, 186, 208, 255))
    d.rectangle([0, 31, 31, 31], fill=(120, 130, 158, 255))
    d.rectangle([0, 0, 0, 31], fill=(190, 198, 218, 255))
    d.rectangle([31, 0, 31, 31], fill=(132, 142, 170, 255))
    _noise(d, rng, [(186, 194, 214, 255), (150, 160, 186, 255)], 0.08)
    return save(img, "tile_marble.png")


def tile_platform():
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    rng = random.Random(505)
    # 足場は上部のみ（下は透過）。石板＋下の梁
    d.rectangle([0, 2, 31, 9], fill=STONE)
    d.rectangle([0, 2, 31, 4], fill=STONE_LIGHT)
    d.rectangle([0, 9, 31, 10], fill=INK)
    d.line([15, 5, 15, 9], fill=STONE_DEEP, width=2)
    # 支えの梁（木）と斜め補強
    d.rectangle([0, 11, 31, 15], fill=WOOD)
    d.rectangle([0, 11, 31, 12], fill=(128, 88, 52, 255))
    d.line([2, 15, 10, 24], fill=WOOD_DARK, width=3)
    d.line([29, 15, 21, 24], fill=WOOD_DARK, width=3)
    _noise(d, rng, [STONE_DARK, STONE_LIGHT], 0.12, box=(0, 2, 32, 10))
    return save(img, "tile_platform.png")


# ================= 装飾 32x32 =================

def _pillar_base_canvas():
    img = Image.new("RGBA", (32, 32), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def _pillar_shaft(d, y0, y1):
    d.rectangle([7, y0, 24, y1], fill=STONE_DARK)
    d.rectangle([7, y0, 10, y1], fill=STONE)
    d.rectangle([21, y0, 24, y1], fill=STONE_DEEP)
    for gx in (13, 17):
        d.line([gx, y0, gx, y1], fill=STONE_DEEP, width=2)
    d.line([7, y0, 7, y1], fill=INK)
    d.line([24, y0, 24, y1], fill=INK)


def pillar_top():
    img, d = _pillar_base_canvas()
    d.rectangle([2, 2, 29, 7], fill=STONE)          # 柱頭の板
    d.rectangle([2, 2, 29, 3], fill=STONE_LIGHT)
    d.rectangle([2, 7, 29, 8], fill=INK)
    d.polygon([(4, 9), (27, 9), (24, 15), (7, 15)], fill=STONE_DARK)
    d.ellipse([3, 9, 10, 15], fill=STONE)           # 渦巻き飾り
    d.ellipse([21, 9, 28, 15], fill=STONE)
    d.ellipse([5, 11, 8, 14], fill=STONE_DEEP)
    d.ellipse([23, 11, 26, 14], fill=STONE_DEEP)
    _pillar_shaft(d, 15, 31)
    return save(img, "pillar_top.png")


def pillar_mid():
    img, d = _pillar_base_canvas()
    _pillar_shaft(d, 0, 31)
    rng = random.Random(606)
    _noise(d, rng, [STONE, STONE_DEEP], 0.1, box=(7, 0, 25, 32))
    return save(img, "pillar_mid.png")


def pillar_base():
    img, d = _pillar_base_canvas()
    _pillar_shaft(d, 0, 17)
    d.polygon([(7, 17), (24, 17), (27, 23), (4, 23)], fill=STONE_DARK)
    d.rectangle([2, 23, 29, 28], fill=STONE)
    d.rectangle([2, 23, 29, 24], fill=STONE_LIGHT)
    d.rectangle([0, 28, 31, 31], fill=STONE_DARK)
    d.rectangle([0, 28, 31, 29], fill=STONE)
    return save(img, "pillar_base.png")


def _window(lit):
    img, d = _pillar_base_canvas()
    # アーチ窓
    body = (196, 116, 40, 255) if lit else (20, 24, 46, 255)
    core = (255, 205, 110, 255) if lit else (30, 36, 64, 255)
    d.rectangle([6, 12, 25, 30], fill=body)
    d.pieslice([6, 2, 25, 22], 180, 360, fill=body)
    d.rectangle([11, 14, 20, 28], fill=core)
    d.pieslice([11, 6, 20, 22], 180, 360, fill=core)
    if lit:  # 人影のような暗いシルエットで奥行き
        d.ellipse([13, 18, 18, 24], fill=(120, 64, 24, 255))
    # 枠と桟
    d.arc([5, 1, 26, 23], 180, 360, fill=STONE, width=2)
    d.line([5, 12, 5, 30], fill=STONE, width=2)
    d.line([26, 12, 26, 30], fill=STONE, width=2)
    d.line([15, 4, 15, 30], fill=STONE_DEEP, width=2)
    d.line([6, 20, 25, 20], fill=STONE_DEEP, width=2)
    d.rectangle([3, 30, 28, 31], fill=STONE_DARK)  # 窓台
    return img


def window_lit():
    return save(_window(True), "window_lit.png")


def window_dark():
    return save(_window(False), "window_dark.png")


def _torch(flame_pts, seed):
    img, d = _pillar_base_canvas()
    rng = random.Random(seed)
    # 炎の外側（橙）・内側（黄）・芯（白）
    d.polygon(flame_pts, fill=(232, 110, 28, 255))
    cx = 16
    inner = [(cx + (x - cx) * 0.55, 20 - (20 - y) * 0.62) for x, y in flame_pts]
    d.polygon(inner, fill=(255, 190, 60, 255))
    core = [(cx + (x - cx) * 0.28, 20 - (20 - y) * 0.36) for x, y in flame_pts]
    d.polygon(core, fill=(255, 242, 200, 255))
    for _ in range(5):  # 火の粉
        d.point((rng.randrange(9, 24), rng.randrange(0, 10)),
                fill=(255, 200, 90, 255))
    # 燭台（受け皿・軸・壁付けブラケット）
    d.polygon([(8, 20), (23, 20), (19, 24), (12, 24)], fill=GOLD)
    d.rectangle([14, 24, 17, 29], fill=(176, 128, 40, 255))
    d.polygon([(11, 31), (20, 31), (17, 28), (14, 28)], fill=GOLD)
    d.line([15, 26, 15, 31], fill=INK)
    return img


def torch_0():
    pts = [(16, 0), (20, 6), (22, 12), (20, 19), (12, 19), (10, 12), (12, 6)]
    return save(_torch(pts, 707), "torch_0.png")


def torch_1():
    pts = [(19, 1), (22, 7), (21, 14), (19, 19), (12, 19), (9, 13),
           (11, 7), (14, 4)]
    return save(_torch(pts, 808), "torch_1.png")


def _door(open_):
    img, d = _pillar_base_canvas()
    # 石の門枠
    d.rectangle([2, 0, 29, 31], fill=STONE_DARK)
    d.rectangle([2, 0, 29, 3], fill=STONE)
    d.rectangle([2, 0, 5, 31], fill=STONE)
    d.rectangle([26, 0, 29, 31], fill=STONE_DEEP)
    if open_:
        d.rectangle([6, 4, 25, 31], fill=(5, 5, 14, 255))  # 暗い内部
        # 開いた扉板（左に寄せて斜め）
        d.polygon([(6, 4), (13, 7), (13, 31), (6, 31)], fill=WOOD_DARK)
        d.line([9, 6, 9, 31], fill=INK, width=1)
        d.ellipse([11, 17, 13, 20], fill=GOLD)
        # 奥の光
        d.rectangle([19, 10, 23, 26], fill=(90, 70, 30, 255))
    else:
        d.rectangle([6, 4, 25, 31], fill=WOOD)
        for x in (10, 15, 20):  # 板の継ぎ目
            d.line([x, 4, x, 31], fill=WOOD_DARK, width=2)
        for y in (9, 24):  # 鉄の帯
            d.rectangle([6, y, 25, y + 3], fill=IRON)
            for x in (8, 15, 22):
                d.point((x, y + 1), fill=STONE_LIGHT)
        d.ellipse([20, 16, 24, 20], fill=GOLD)  # 取っ手
        d.ellipse([21, 17, 23, 19], fill=WOOD_DARK)
    return img


def door_closed():
    return save(_door(False), "door_closed.png")


def door_open():
    return save(_door(True), "door_open.png")


def _banner(main, dark, emblem):
    img, d = _pillar_base_canvas()
    d.rectangle([3, 1, 28, 3], fill=GOLD)  # 横棒
    d.ellipse([1, 0, 5, 4], fill=GOLD)
    d.ellipse([26, 0, 30, 4], fill=GOLD)
    # 旗（下端はV字カット）
    d.polygon([(6, 4), (25, 4), (25, 28), (15, 21), (6, 28)], fill=main)
    d.polygon([(6, 4), (11, 4), (11, 24), (6, 28)], fill=dark)  # 左影
    d.line([6, 4, 6, 28], fill=INK)
    d.line([25, 4, 25, 28], fill=INK)
    if emblem == "bat":  # コウモリ紋
        d.ellipse([13, 10, 18, 16], fill=GOLD)
        d.polygon([(13, 11), (7, 8), (9, 14), (13, 14)], fill=GOLD)
        d.polygon([(18, 11), (24, 8), (22, 14), (18, 14)], fill=GOLD)
        d.polygon([(14, 10), (15, 7), (16, 10)], fill=GOLD)
        d.polygon([(16, 10), (17, 7), (18, 10)], fill=GOLD)
    else:  # 十字紋
        d.rectangle([14, 7, 17, 19], fill=(220, 226, 240, 255))
        d.rectangle([10, 11, 21, 14], fill=(220, 226, 240, 255))
    return img


def banner_red():
    return save(_banner(RED, RED_DARK, "bat"), "banner_red.png")


def banner_blue():
    return save(_banner(BLUE_BANNER, (22, 34, 82, 255), "cross"),
                "banner_blue.png")


def statue():
    img, d = _pillar_base_canvas()
    # 台座
    d.rectangle([5, 26, 26, 31], fill=STONE_DARK)
    d.rectangle([5, 26, 26, 27], fill=STONE)
    # ローブ姿の像（フード・腕組み）
    d.polygon([(16, 3), (22, 10), (24, 26), (8, 26), (10, 10)], fill=STONE)
    d.polygon([(16, 3), (22, 10), (24, 26), (18, 26), (18, 8)], fill=STONE_DARK)
    d.ellipse([12, 5, 20, 13], fill=STONE_DARK)       # フード内（影）
    d.ellipse([14, 8, 18, 12], fill=(16, 18, 34, 255))  # 顔の闇
    d.point((15, 10), fill=(255, 80, 60, 255))        # 赤い目
    d.point((17, 10), fill=(255, 80, 60, 255))
    d.line([11, 17, 21, 20], fill=STONE_DEEP, width=3)  # 腕
    d.line([21, 17, 11, 20], fill=STONE_DEEP, width=3)
    for x in (12, 16, 20):  # ローブの縦ひだ
        d.line([x, 20, x - 1, 26], fill=STONE_DEEP, width=1)
    return save(img, "statue.png")


def coffin():
    img, d = _pillar_base_canvas()
    # 立てかけた棺（六角形）
    pts = [(11, 2), (20, 2), (25, 10), (22, 30), (9, 30), (6, 10)]
    d.polygon(pts, fill=(74, 44, 66, 255))
    d.line(pts + [pts[0]], fill=INK, width=2)
    inner = [(12, 5), (19, 5), (22, 11), (20, 27), (11, 27), (9, 11)]
    d.line(inner + [inner[0]], fill=(110, 70, 96, 255), width=1)
    # 金の十字
    d.rectangle([14, 9, 17, 20], fill=GOLD)
    d.rectangle([11, 13, 20, 16], fill=GOLD)
    d.line([15, 22, 15, 27], fill=(46, 26, 42, 255), width=2)
    return save(img, "coffin.png")


def chandelier():
    img = Image.new("RGBA", (64, 32), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    # 鎖
    for y in range(0, 9, 3):
        d.ellipse([30, y, 33, y + 3], outline=GOLD)
    d.ellipse([28, 8, 35, 15], fill=GOLD)  # 中心の球
    # 腕（左右対称に3本ずつ）
    candle_xs = [6, 18, 30, 34, 46, 58]
    for i, cx in enumerate(candle_xs):
        base_y = 24 if i in (0, 5) else (20 if i in (1, 4) else 17)
        d.line([32, 16, cx, base_y + 3], fill=(176, 128, 40, 255), width=2)
        d.line([cx, base_y + 3, cx, base_y], fill=GOLD, width=2)
        # ろうそく
        d.rectangle([cx - 2, base_y - 7, cx + 2, base_y], fill=(232, 226, 205, 255))
        d.rectangle([cx - 4, base_y, cx + 4, base_y + 2], fill=GOLD)
        # 炎
        fh = 7 if i % 2 == 0 else 5
        d.polygon([(cx, base_y - 7 - fh), (cx + 3, base_y - 7),
                   (cx - 3, base_y - 7)], fill=(255, 170, 50, 255))
        d.polygon([(cx, base_y - 7 - fh + 3), (cx + 1, base_y - 7),
                   (cx - 1, base_y - 7)], fill=(255, 242, 200, 255))
    # 下の飾り
    d.polygon([(32, 15), (35, 21), (32, 27), (29, 21)], fill=RED)
    return save(img, "chandelier.png")


# ================= コンタクトシート =================

def contact_sheet(names):
    # 背景レイヤーは横2枚並べて継ぎ目も確認できるようにする
    rows = []
    bg_names = ["bg_sky.png", "bg_castle.png", "bg_pillars.png", "bg_fence.png"]
    # 重ね合わせプレビュー（sky+castle+pillars+fence）
    stack = Image.open(os.path.join(OUT, "bg_sky.png")).convert("RGBA")
    for n in bg_names[1:]:
        stack.alpha_composite(Image.open(os.path.join(OUT, n)).convert("RGBA"))
    stack_small = stack.resize((640, 214), Image.NEAREST)
    rows.append(("stacked preview (sky+castle+pillars+fence)", stack_small))
    for n in bg_names:
        im = Image.open(os.path.join(OUT, n)).convert("RGBA")
        pair = Image.new("RGBA", (960, 320), (24, 26, 48, 255))
        pair.alpha_composite(im, (0, 0))
        pair2 = Image.new("RGBA", (1920, 320), (24, 26, 48, 255))
        pair2.alpha_composite(pair, (0, 0))
        pair2.alpha_composite(pair, (960, 0))
        rows.append((n + " x2 (seam check)", pair2.resize((640, 107),
                                                          Image.NEAREST)))
    # タイル・装飾は4倍拡大、タイルは4x4敷き詰めも併記
    small = [n for n in names if n not in bg_names]
    cell, scale, cols = 32 * 4 + 8, 4, 6
    grid_rows = (len(small) + cols - 1) // cols
    grid = Image.new("RGBA", (cols * cell, grid_rows * (cell + 16)),
                     (24, 26, 48, 255))
    gd = ImageDraw.Draw(grid)
    for i, n in enumerate(small):
        im = Image.open(os.path.join(OUT, n)).convert("RGBA")
        big = im.resize((im.width * scale, im.height * scale), Image.NEAREST)
        x = (i % cols) * cell + 4
        y = (i // cols) * (cell + 16) + 4
        # 市松模様で透過を見せる
        for cy in range(0, 128, 16):
            for cx in range(0, 128, 16):
                if (cx // 16 + cy // 16) % 2 == 0:
                    gd.rectangle([x + cx, y + cy, x + cx + 15, y + cy + 15],
                                 fill=(40, 44, 72, 255))
        grid.alpha_composite(big, (x, y))
        gd.text((x, y + 130), n.replace(".png", ""), fill=(220, 226, 245, 255))
    rows.append(("tiles & decor x4", grid))

    width = max(r[1].width for r in rows) + 16
    height = sum(r[1].height + 22 for r in rows) + 8
    sheet = Image.new("RGBA", (width, height), (14, 16, 34, 255))
    sd = ImageDraw.Draw(sheet)
    y = 8
    for label, im in rows:
        sd.text((8, y), label, fill=(255, 220, 150, 255))
        sheet.alpha_composite(im, (8, y + 16))
        y += im.height + 22
    return save(sheet, "contact_sheet.png")


def main():
    names = [
        bg_sky(), bg_castle(), bg_pillars(), bg_fence(),
        tile_stone_top(), tile_stone(), tile_brick_dark(), tile_marble(),
        tile_platform(),
        pillar_top(), pillar_mid(), pillar_base(),
        window_lit(), window_dark(), torch_0(), torch_1(),
        door_closed(), door_open(), banner_red(), banner_blue(),
        statue(), coffin(), chandelier(),
    ]
    names.append(contact_sheet(names))
    for n in names:
        im = Image.open(os.path.join(OUT, n))
        print(f"{n}: {im.width}x{im.height}")


if __name__ == "__main__":
    main()
