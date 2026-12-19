#!/usr/bin/env python3
"""
悪魔城風2Dアクション用アセット（新敵・アイテム・エフェクト・UI）の手続き生成プロトタイプ。

C#移植メモ:
- 描画は矩形・楕円・線・ポリゴン（とタイトル文字のフォント描画）だけ。
  PILの ImageDraw.rectangle / ellipse / line / polygon がそのまま対応する。
- PILは左上原点・Y下向き。UnityのTexture2D.SetPixelは左下原点・Y上向きなので、
  移植時は y_unity = height - 1 - y_pil とY反転すること（図形の座標も同様に反転）。
- PILの座標はピクセル境界寄りで、rectangle/ellipseは両端ピクセルを含む。
  C#側で自前ラスタライズする場合は右端・下端の扱いを合わせて1pxずれを防ぐこと。
- 色はRGBAタプル。輪郭はほぼ黒 (18,16,28,255)、暗い紺背景で読める明度を確保。
- title_logoの文字はシステムの日本語フォント（Noto Serif CJK Bold）を使用。
  C#移植時はフォント描画を別途用意するか、生成済みPNGをそのまま使うこと。
"""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

OUT = Path(__file__).resolve().parent
INK = (18, 16, 28, 255)          # ほぼ黒の輪郭
WHITE = (245, 248, 255, 255)
GOLD = (245, 190, 70, 255)
GOLD_D = (170, 115, 30, 255)
RED = (215, 45, 55, 255)
RED_D = (140, 25, 40, 255)
BLUE = (70, 140, 240, 255)
PALE = (190, 225, 255, 255)      # 青白い光
SILVER = (200, 210, 225, 255)
STEEL = (130, 145, 170, 255)
STEEL_D = (80, 92, 115, 255)


def canvas(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def rect(d, box, fill, outline=INK, width=1):
    d.rectangle(box, fill=fill, outline=outline, width=width)


def ell(d, box, fill, outline=INK, width=1):
    d.ellipse(box, fill=fill, outline=outline, width=width)


def poly(d, pts, fill, outline=INK):
    d.polygon(pts, fill=fill, outline=outline)


def line(d, pts, fill, width=2):
    d.line(pts, fill=fill, width=width)


# ---------------------------------------------------------------- 新敵 32x32
def ghost(frame):
    img, d = canvas(32, 32)
    sway = 1 if frame else -1
    # 体: ドーム＋波打つ裾
    hem = []
    for i in range(7):
        x = 6 + i * 3.4
        y = 27 + (2 if (i + frame) % 2 else -1)
        hem.append((x, y))
    body = [(6, 26), (6, 14), (9, 6), (14, 3), (20, 3), (25, 7), (26, 14), (26, 26)] + hem[::-1]
    poly(d, body, (238, 244, 255, 255))
    poly(d, [(20, 4), (25, 7), (26, 14), (26, 25), (22, 27), (21, 12)],
         (200, 216, 242, 255), outline=None)  # 右側の陰
    # 腕（右向きに前へ）
    ell(d, [23, 15 + sway, 30, 19 + sway], WHITE)
    ell(d, [2, 16 - sway, 8, 20 - sway], WHITE)
    # 顔
    ell(d, [17, 10, 20, 15], INK, outline=None)
    ell(d, [11, 10, 14, 15], INK, outline=None)
    ell(d, [14, 17, 18, 21], (60, 60, 95, 255), outline=None)
    d.point((18, 11), fill=WHITE)
    return img


def zombie(frame):
    img, d = canvas(32, 32)
    skin = (165, 205, 125, 255)
    skin_d = (120, 165, 95, 255)
    step = 2 if frame else -2
    # 脚
    rect(d, [10 + step, 22, 14 + step, 30], (70, 60, 90, 255))
    rect(d, [17 - step, 22, 21 - step, 30], (55, 48, 75, 255))
    rect(d, [9 + step, 29, 15 + step, 31], (60, 45, 35, 255))   # 靴
    rect(d, [16 - step, 29, 22 - step, 31], (60, 45, 35, 255))
    # 胴（破れた服）
    poly(d, [(9, 13), (20, 13), (21, 23), (17, 21), (14, 24), (11, 21), (8, 23)],
         (135, 105, 145, 255))
    rect(d, [12, 16, 16, 20], skin_d, outline=None)  # 破れから見える肌
    # 前に伸ばした腕（右向き）
    bob = 1 if frame else -1
    rect(d, [18, 14 + bob, 29, 17 + bob], skin)
    rect(d, [27, 13 + bob, 30, 18 + bob], skin_d)
    rect(d, [17, 18 - bob, 27, 20 - bob], skin_d)
    # 頭
    rect(d, [10, 3, 20, 13], skin)
    rect(d, [10, 3, 20, 6], (60, 70, 50, 255), outline=None)  # 髪
    ell(d, [16, 7, 19, 10], (240, 240, 200, 255))              # 目
    d.point((17, 8), fill=RED)
    line(d, [(15, 12), (20, 12)], INK, 1)                      # 口
    line(d, [(17, 11), (17, 13)], WHITE, 1)                    # 牙
    return img


def armor(frame):
    img, d = canvas(32, 32)
    bob = 1 if frame else 0
    # 槍（右斜め上へ）
    line(d, [(14, 24), (29, 5)], (150, 105, 60, 255), 2)
    poly(d, [(29, 2), (31, 7), (26, 7)], SILVER)
    # 脚
    rect(d, [10, 22, 14, 29], STEEL_D)
    rect(d, [17, 22, 21, 29], STEEL)
    rect(d, [9, 29, 15, 31], STEEL_D)
    rect(d, [16, 29, 22, 31], STEEL_D)
    # 胴鎧
    poly(d, [(9, 12 + bob), (21, 12 + bob), (22, 22), (8, 22)], SILVER)
    line(d, [(15, 13 + bob), (15, 21)], STEEL, 2)
    rect(d, [8, 20, 22, 22], GOLD_D)                            # ベルト
    ell(d, [13, 15 + bob, 17, 19 + bob], GOLD)                  # 胸の紋章
    # 盾（左）
    poly(d, [(2, 13 + bob), (9, 13 + bob), (9, 21), (5, 25), (2, 21)], STEEL)
    poly(d, [(4, 15 + bob), (7, 15 + bob), (7, 20), (5, 22), (4, 20)], RED_D, outline=None)
    # 腕と槍を握る手
    rect(d, [19, 14 + bob, 24, 17 + bob], STEEL)
    ell(d, [22, 13 + bob, 26, 17 + bob], STEEL_D)
    # 兜＋赤い羽飾り
    poly(d, [(8, 4), (13, 1), (15, 5), (11, 7)], RED)
    rect(d, [10, 4 + bob, 20, 12 + bob], SILVER)
    rect(d, [10, 4 + bob, 20, 6 + bob], STEEL, outline=None)
    rect(d, [14, 8 + bob, 20, 10 + bob], INK, outline=None)     # スリット
    d.point((18, 8 + bob), fill=RED)                            # 光る目
    line(d, [(15, 6 + bob), (15, 12 + bob)], STEEL_D, 1)
    return img


def medusa(frame):
    img, d = canvas(32, 32)
    bob = 1 if frame else -1
    snake = (70, 165, 90, 255)
    snake_d = (45, 120, 65, 255)
    # 蛇髪（放射状の線＋頭）
    import math
    for i in range(9):
        ang = math.radians(150 - i * 32 + (6 if frame else -6))
        x0, y0 = 16, 13 + bob
        x1 = x0 + math.cos(ang) * 10
        y1 = y0 - math.sin(ang) * 10
        x2 = x0 + math.cos(ang + 0.35) * 14
        y2 = y0 - math.sin(ang + 0.35) * 13
        line(d, [(x0, y0), (x1, y1), (x2, y2)], snake if i % 2 else snake_d, 3)
        ell(d, [x2 - 2, y2 - 2, x2 + 2, y2 + 2], snake)
        d.point((x2 + 1, y2 - 1), fill=RED)
    # 顔
    ell(d, [9, 7 + bob, 23, 22 + bob], (205, 230, 190, 255))
    poly(d, [(12, 21 + bob), (20, 21 + bob), (17, 28 + bob), (14, 28 + bob)],
         (180, 210, 165, 255))  # 首〜浮遊する裾
    ell(d, [12, 13 + bob, 15, 16 + bob], RED, outline=None)
    ell(d, [18, 13 + bob, 21, 16 + bob], RED, outline=None)
    line(d, [(11, 12 + bob), (15, 11 + bob)], INK, 1)   # 眉
    line(d, [(18, 11 + bob), (22, 12 + bob)], INK, 1)
    line(d, [(14, 19 + bob), (19, 19 + bob)], (150, 40, 60, 255), 1)  # 口
    line(d, [(15, 19 + bob), (15, 21 + bob)], WHITE, 1)  # 牙
    line(d, [(18, 19 + bob), (18, 21 + bob)], WHITE, 1)
    return img


# ---------------------------------------------------------------- アイテム 32x32
def heart_big():
    img, d = canvas(32, 32)
    poly(d, [(16, 28), (4, 15), (5, 7), (10, 4), (15, 7), (16, 9),
             (17, 7), (22, 4), (27, 7), (28, 15)], RED)
    poly(d, [(16, 28), (20, 18), (27, 12), (28, 15)], RED_D, outline=None)
    ell(d, [8, 7, 13, 12], (255, 170, 170, 255), outline=None)
    return img


def coin():
    img, d = canvas(32, 32)
    ell(d, [5, 4, 27, 28], GOLD)
    ell(d, [8, 7, 24, 25], (255, 220, 120, 255), outline=GOLD_D)
    poly(d, [(16, 10), (18, 14), (22, 14), (19, 17), (20, 21),
             (16, 18), (12, 21), (13, 17), (10, 14), (14, 14)], GOLD_D, outline=None)
    return img


def gem(color, dark):
    img, d = canvas(32, 32)
    poly(d, [(16, 3), (26, 12), (16, 29), (6, 12)], color)
    poly(d, [(6, 12), (26, 12), (16, 29)], dark, outline=None)
    poly(d, [(16, 3), (19, 9), (13, 9)], WHITE, outline=None)
    line(d, [(6, 12), (26, 12)], INK, 1)
    line(d, [(11, 12), (16, 29)], INK, 1)
    line(d, [(21, 12), (16, 29)], INK, 1)
    return img


def axe():
    img, d = canvas(32, 32)
    line(d, [(9, 29), (21, 8)], (150, 105, 60, 255), 4)
    line(d, [(9, 29), (21, 8)], INK, 1)
    poly(d, [(18, 3), (29, 5), (28, 16), (21, 13), (19, 8)], SILVER)
    poly(d, [(25, 5), (29, 5), (28, 16), (25, 13)], WHITE, outline=None)
    ell(d, [17, 8, 22, 13], GOLD_D)
    return img


def holy_water():
    img, d = canvas(32, 32)
    rect(d, [13, 3, 19, 7], (170, 120, 70, 255))                 # コルク
    poly(d, [(13, 7), (19, 7), (24, 14), (24, 27), (8, 27), (8, 14)],
         (150, 210, 245, 255))
    poly(d, [(9, 18), (23, 18), (23, 26), (9, 26)], (60, 150, 235, 255), outline=None)
    rect(d, [14, 15, 18, 24], GOLD, outline=None)                # 十字ラベル
    rect(d, [12, 17, 20, 20], GOLD, outline=None)
    line(d, [(11, 10), (11, 24)], WHITE, 2)
    return img


def meat():
    img, d = canvas(32, 32)
    ell(d, [4, 6, 25, 24], (190, 80, 70, 255))
    ell(d, [7, 9, 18, 18], (225, 130, 110, 255), outline=None)
    line(d, [(20, 19), (27, 27)], WHITE, 5)
    ell(d, [23, 24, 29, 29], WHITE)
    ell(d, [26, 21, 31, 26], WHITE)
    ell(d, [10, 11, 15, 15], (255, 200, 180, 255), outline=None)
    return img


def potion():
    img, d = canvas(32, 32)
    rect(d, [13, 2, 19, 6], GOLD_D)
    rect(d, [14, 6, 18, 11], SILVER)
    ell(d, [6, 11, 26, 30], (120, 220, 160, 255))
    ell(d, [8, 18, 24, 29], (40, 180, 90, 255), outline=None)
    ell(d, [11, 21, 14, 24], PALE, outline=None)
    ell(d, [18, 24, 20, 26], PALE, outline=None)
    line(d, [(10, 14), (10, 22)], WHITE, 2)
    return img


def key():
    img, d = canvas(32, 32)
    ell(d, [3, 8, 16, 21], GOLD)
    ell(d, [7, 12, 12, 17], (0, 0, 0, 0))
    line(d, [(14, 16), (28, 16)], GOLD, 4)
    rect(d, [23, 16, 26, 23], GOLD)
    rect(d, [27, 16, 30, 20], GOLD)
    d.point((7, 10), fill=WHITE)
    return img


def cross():
    img, d = canvas(32, 32)
    rect(d, [13, 3, 19, 29], GOLD)
    rect(d, [6, 10, 26, 16], GOLD)
    rect(d, [14, 4, 16, 28], (255, 230, 150, 255), outline=None)
    ell(d, [14, 11, 18, 15], RED)
    return img


def money_bag():
    img, d = canvas(32, 32)
    poly(d, [(12, 8), (20, 8), (25, 15), (26, 25), (21, 29), (11, 29), (6, 25), (7, 15)],
         (170, 130, 80, 255))
    rect(d, [11, 6, 21, 10], GOLD_D)
    poly(d, [(13, 6), (16, 2), (19, 6)], (200, 160, 100, 255))
    ell(d, [12, 16, 20, 24], GOLD)
    line(d, [(16, 17), (16, 23)], GOLD_D, 2)
    return img


# ---------------------------------------------------------------- エフェクト
def explosion(frame):
    import math
    img, d = canvas(64, 64)
    radii = [14, 24, 30, 20][frame]
    layers = [((215, 70, 30, 255), 1.0), ((245, 140, 40, 255), 0.72),
              ((255, 210, 90, 255), 0.45), (WHITE, 0.22)]
    for color, scale in layers:
        pts = []
        spikes = 12
        for i in range(spikes * 2):
            ang = math.pi * i / spikes + frame * 0.35
            r = radii * scale * (1.0 if i % 2 == 0 else 0.62)
            pts.append((32 + math.cos(ang) * r, 32 + math.sin(ang) * r))
        poly(d, pts, color, outline=INK if scale == 1.0 else None)
    if frame >= 2:  # 飛び散る破片
        for x, y in [(8, 12), (54, 10), (58, 46), (10, 52), (32, 4)]:
            rect(d, [x, y, x + 3, y + 3], GOLD)
    return img


def dust(frame):
    img, d = canvas(32, 32)
    spread = frame * 4
    alpha = [210, 160, 105][frame]
    for cx, cy, r in [(16, 20, 7), (10 - spread // 2, 23, 5), (22 + spread // 2, 23, 5),
                      (13, 15 - frame, 4), (20, 16 - frame, 4)]:
        ell(d, [cx - r - 2, cy - r + 3, cx + r + 2, cy + r],
            (215, 210, 200, alpha), outline=(120, 115, 110, alpha))
    return img


def soul(frame):
    img, d = canvas(32, 32)
    sway = [0, 2, -2][frame]
    outer = [(16 + sway, 2), (22, 12), (24, 20), (20, 27), (12, 27), (8, 20), (10, 12)]
    poly(d, outer, (90, 170, 245, 235))
    inner = [(16 + sway, 9), (20, 16), (20, 22), (16, 26), (12, 22), (12, 16)]
    poly(d, inner, PALE, outline=None)
    ell(d, [14 + sway // 2, 17, 18 + sway // 2, 23], WHITE, outline=None)
    ell(d, [13, 13, 15, 16], INK, outline=None)   # 目
    ell(d, [18, 13, 20, 16], INK, outline=None)
    return img


def slash_big():
    img, d = canvas(64, 64)
    # 太い三日月をポリゴン帯で描く（外側の弧→内側の弧を逆順）
    import math
    outer, inner = [], []
    for i in range(17):
        t = i / 16
        ang = math.radians(-80 + t * 215)
        outer.append((32 + math.cos(ang) * 29, 32 + math.sin(ang) * 29))
        inner.append((32 + math.cos(ang) * (29 - 8 * math.sin(math.pi * t)),
                      32 + math.sin(ang) * (29 - 8 * math.sin(math.pi * t))))
    poly(d, outer + inner[::-1], (255, 225, 130, 255))
    outer2, inner2 = [], []
    for i in range(17):
        t = i / 16
        ang = math.radians(-80 + t * 215)
        outer2.append((32 + math.cos(ang) * 27, 32 + math.sin(ang) * 27))
        inner2.append((32 + math.cos(ang) * (27 - 3.5 * math.sin(math.pi * t)),
                       32 + math.sin(ang) * (27 - 3.5 * math.sin(math.pi * t))))
    poly(d, outer2 + inner2[::-1], WHITE, outline=None)
    return img


# ---------------------------------------------------------------- UI
def find_jp_font(size):
    candidates = [
        "/usr/share/fonts/opentype/noto/NotoSerifCJK-Bold.ttc",
        "/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc",
    ]
    for path in candidates:
        if Path(path).exists():
            try:
                return ImageFont.truetype(path, size)
            except OSError:
                pass
    return None


def title_logo():
    img, d = canvas(512, 128)
    # 満月
    ell(d, [368, 6, 486, 124], (250, 238, 195, 255))
    ell(d, [392, 26, 420, 52], (232, 214, 160, 255), outline=None)
    ell(d, [432, 66, 458, 90], (232, 214, 160, 255), outline=None)
    # コウモリの影
    for cx, cy, s in [(352, 26, 11), (322, 48, 8)]:
        poly(d, [(cx - s, cy), (cx - s // 2, cy - 4), (cx, cy),
                 (cx + s // 2, cy - 4), (cx + s, cy), (cx, cy + 4)], INK, outline=None)
    # 城のシルエット（下部）
    poly(d, [(330, 128), (330, 96), (344, 96), (344, 82), (352, 70), (360, 82),
             (360, 96), (374, 96), (374, 128)], (30, 28, 55, 255), outline=None)
    font = find_jp_font(76)
    text = "月下の城" if font else "MOONLIT CASTLE"
    if not font:
        font = ImageFont.load_default()
    x, y = 28, 14
    for dx, dy in [(3, 0), (-3, 0), (0, 3), (0, -3), (2, 2), (-2, -2), (2, -2), (-2, 2)]:
        d.text((x + dx, y + dy), text, font=font, fill=INK)
    d.text((x, y), text, font=font, fill=(250, 215, 130, 255))
    line(d, [(30, 116), (340, 116)], GOLD, 3)
    poly(d, [(348, 116), (338, 111), (338, 121)], GOLD, outline=None)
    return img


def hp_frame():
    img, d = canvas(256, 32)
    rect(d, [0, 0, 255, 31], (35, 30, 55, 255), outline=GOLD, width=3)
    rect(d, [8, 8, 247, 23], (70, 18, 28, 255), outline=INK, width=1)
    for i in range(9):  # 目盛り
        x = 32 + i * 24
        line(d, [(x, 9), (x, 22)], (120, 60, 70, 255), 1)
    for cx in (4, 251):  # 角の宝石
        poly(d, [(cx, 2), (cx + 5, 8), (cx, 14), (cx - 5, 8)], RED)
    return img


SPRITES = {}
for _name, _fn in [("ghost", ghost), ("zombie", zombie), ("armor", armor), ("medusa", medusa)]:
    for _f in (0, 1):
        SPRITES[f"{_name}_{_f}"] = _fn(_f)
SPRITES.update({
    "heart_big": heart_big(), "coin": coin(),
    "gem_red": gem(RED, RED_D), "gem_blue": gem(BLUE, (35, 80, 180, 255)),
    "axe": axe(), "holy_water": holy_water(), "meat": meat(),
    "potion": potion(), "key": key(), "cross": cross(),
    "money_bag": money_bag(),
    "slash_big": slash_big(), "title_logo": title_logo(), "hp_frame": hp_frame(),
})
for _f in range(4):
    SPRITES[f"explosion_{_f}"] = explosion(_f)
for _f in range(3):
    SPRITES[f"dust_{_f}"] = dust(_f)
for _f in range(3):
    SPRITES[f"soul_{_f}"] = soul(_f)


def contact_sheet(sprites):
    bg = (16, 18, 42, 255)  # 暗い紺
    small = [(n, im) for n, im in sprites.items() if im.width <= 64]
    cols = 6
    cell_w, cell_h = 64 * 4 + 12, 64 * 4 + 26
    rows = (len(small) + cols - 1) // cols
    sheet_w = cols * cell_w + 12
    sheet_h = rows * cell_h + 12 + 128 + 16 + 64 + 16
    sheet = Image.new("RGBA", (sheet_w, sheet_h), bg)
    d = ImageDraw.Draw(sheet)
    for i, (name, im) in enumerate(small):
        cx = 12 + (i % cols) * cell_w
        cy = 12 + (i // cols) * cell_h
        big = im.resize((im.width * 4, im.height * 4), Image.NEAREST)
        sheet.alpha_composite(big, (cx + (256 - big.width) // 2, cy + (256 - big.height) // 2))
        d.text((cx + 4, cy + 258), name, fill=(220, 225, 245, 255))
    y = 12 + rows * cell_h
    sheet.alpha_composite(sprites["title_logo"], (12, y))
    d.text((530, y + 56), "title_logo (1x)", fill=(220, 225, 245, 255))
    y += 128 + 16
    hp = sprites["hp_frame"].resize((512, 64), Image.NEAREST)
    sheet.alpha_composite(hp, (12, y))
    d.text((530, y + 24), "hp_frame (2x)", fill=(220, 225, 245, 255))
    return sheet


def main():
    for name, im in SPRITES.items():
        im.save(OUT / f"{name}.png")
    contact_sheet(SPRITES).save(OUT / "contact_sheet.png")
    print(f"{len(SPRITES)} sprites + contact_sheet.png -> {OUT}")


if __name__ == "__main__":
    main()
