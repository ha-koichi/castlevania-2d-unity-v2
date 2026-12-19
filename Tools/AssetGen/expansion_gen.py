#!/usr/bin/env python3
"""Unity 2D悪魔城風ゲーム 追加スプライトの手続き生成。

PILの矩形・楕円・線・ポリゴンだけで描く。画像生成AI・外部素材は不使用。
実行すると同フォルダに透過PNG群と contact_sheet.png を出力する。
title_logo.png は既存素材をそのままコピーする（再生成しない）。

C#移植メモ:
- PILは左上原点・Y下向き、Unity Texture2D.SetPixelは左下原点・Y上向き。
  埋め込みデータ化する場合は既存 encode_assets.py と同じく
  y_unity = height - 1 - y_pil の上下反転を復元側で行うこと。
- 輪郭はアルファマスクを1px膨張させた黒シルエットを背面に敷いて付けている。
"""
import os
import shutil

from PIL import Image, ImageDraw, ImageFilter, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
OUTLINE = (10, 8, 18, 255)  # ほぼ黒

# --- パレット（既存アセットに合わせた暗い紺・金・赤） ---
PURPLE_D = (52, 36, 78, 255)
PURPLE = (86, 58, 128, 255)
PURPLE_L = (128, 96, 176, 255)
RED = (214, 40, 48, 255)
RED_D = (140, 24, 36, 255)
GREEN = (92, 168, 72, 255)
GREEN_D = (52, 110, 48, 255)
GREEN_L = (150, 214, 110, 255)
BONE = (238, 232, 214, 255)
BONE_D = (196, 186, 158, 255)
ORANGE = (244, 124, 28, 255)
YELLOW = (252, 196, 48, 255)
WHITE_HOT = (255, 246, 214, 255)
WOOD = (122, 78, 42, 255)
WOOD_D = (84, 52, 28, 255)
WOOD_L = (166, 112, 62, 255)
GOLD = (232, 178, 60, 255)
GOLD_L = (252, 222, 130, 255)
STONE = (86, 94, 120, 255)
STONE_D = (52, 58, 84, 255)
STONE_L = (132, 142, 172, 255)
METAL = (176, 186, 208, 255)
METAL_D = (104, 114, 140, 255)


def canvas(w=32, h=32):
    return Image.new("RGBA", (w, h), (0, 0, 0, 0))


def add_outline(img, color=OUTLINE):
    """アルファを1px膨張させたシルエットを背面に敷いて輪郭を付ける。"""
    alpha = img.getchannel("A").point(lambda a: 255 if a > 0 else 0)
    grown = alpha.filter(ImageFilter.MaxFilter(3))
    back = Image.new("RGBA", img.size, color)
    back.putalpha(grown)
    back.alpha_composite(img)
    return back


def save(img, name, outline=True):
    if outline:
        img = add_outline(img)
    img.save(os.path.join(HERE, name + ".png"))
    return img


# ---------------------------------------------------------------- 蜘蛛
def spider(frame):
    img = canvas()
    d = ImageDraw.Draw(img)
    # 糸（天井から）
    d.line([(13, 0), (13, 12)], fill=(210, 214, 230, 200), width=1)
    # 脚：左右4本ずつ、関節で折れる。フレームで上下を入れ替える
    lift = 2 if frame == 0 else -2
    leg_sets = [
        # (付け根, 関節, 先端) 左側（後ろ）
        ((11, 15), (4, 9 - lift), (1, 16 - lift)),
        ((10, 18), (3, 15 + lift), (0, 22 + lift)),
        ((11, 21), (5, 24 - lift), (2, 30)),
        ((13, 23), (9, 28 + lift), (7, 31)),
        # 右側（前）
        ((19, 14), (25, 8 + lift), (29, 13 + lift)),
        ((21, 17), (28, 14 - lift), (31, 19 - lift)),
        ((21, 20), (28, 23 + lift), (30, 29)),
        ((19, 23), (24, 28 - lift), (23, 31)),
    ]
    for root, joint, tip in leg_sets:
        d.line([root, joint, tip], fill=PURPLE_D, width=2)
        d.point(joint, fill=PURPLE_L)
    # 腹部
    d.ellipse([5, 11, 20, 26], fill=PURPLE)
    d.ellipse([7, 12, 15, 19], fill=PURPLE_L)
    # 腹部の赤い模様（砂時計型）
    d.polygon([(12, 14), (15, 18), (12, 22), (9, 18)], fill=RED)
    d.point((12, 18), fill=YELLOW)
    # 頭胸部（右向き）
    d.ellipse([17, 14, 27, 24], fill=PURPLE_D)
    d.ellipse([19, 15, 24, 19], fill=PURPLE)
    # 目（赤く光る、大小）
    d.ellipse([23, 17, 26, 20], fill=RED)
    d.point((24, 18), fill=WHITE_HOT)
    d.point((22, 16), fill=RED)
    d.point((22, 21), fill=RED)
    # 牙
    d.polygon([(25, 22), (27, 22), (26, 26)], fill=BONE)
    d.polygon([(22, 23), (24, 23), (23, 26)], fill=BONE_D)
    return img


# ---------------------------------------------------------------- 小鬼
def fleaman(frame):
    img = canvas()
    d = ImageDraw.Draw(img)
    if frame == 0:
        # しゃがみ：低く構える
        body = [11, 14, 22, 25]
        head_c = (19, 11)
        arm_l = [(13, 19), (7, 24), (5, 28)]
        arm_r = [(21, 19), (27, 23), (29, 27)]
        leg_l = [(13, 24), (8, 27), (4, 28)]
        leg_r = [(20, 24), (25, 27), (29, 28)]
    else:
        # 跳躍：体が伸び、手足が開く
        body = [12, 11, 22, 22]
        head_c = (19, 8)
        arm_l = [(13, 15), (6, 11), (3, 6)]
        arm_r = [(21, 15), (27, 11), (30, 6)]
        leg_l = [(14, 21), (10, 26), (7, 30)]
        leg_r = [(20, 21), (24, 25), (28, 28)]
    # 手足（先に描いて胴の後ろへ）
    for limb in (arm_l, arm_r, leg_l, leg_r):
        d.line(limb, fill=GREEN_D, width=3)
        d.ellipse([limb[-1][0] - 2, limb[-1][1] - 2,
                   limb[-1][0] + 2, limb[-1][1] + 2], fill=GREEN)
    # 胴
    d.ellipse(body, fill=GREEN)
    d.ellipse([body[0] + 3, body[1] + 3, body[0] + 9, body[1] + 10], fill=GREEN_L)
    # 腰布
    d.rectangle([body[0] + 1, body[3] - 5, body[2] - 1, body[3] - 1], fill=WOOD)
    d.polygon([(15, body[3] - 1), (19, body[3] - 1), (17, body[3] + 3)], fill=WOOD_D)
    # 大きな耳（左右に張る）
    hx, hy = head_c
    d.polygon([(hx - 4, hy - 2), (hx - 12, hy - 7), (hx - 5, hy + 3)], fill=GREEN_D)
    d.polygon([(hx - 5, hy - 1), (hx - 10, hy - 5), (hx - 6, hy + 1)], fill=(214, 140, 120, 255))
    d.polygon([(hx + 4, hy - 3), (hx + 10, hy - 9), (hx + 6, hy + 2)], fill=GREEN_D)
    # 角
    d.polygon([(hx - 2, hy - 5), (hx, hy - 11), (hx + 2, hy - 5)], fill=BONE)
    # 頭
    d.ellipse([hx - 6, hy - 6, hx + 6, hy + 6], fill=GREEN)
    d.ellipse([hx - 4, hy - 5, hx + 1, hy], fill=GREEN_L)
    # 目（黄色に赤い瞳）と牙の口
    d.ellipse([hx + 2, hy - 2, hx + 5, hy + 1], fill=YELLOW)
    d.point((hx + 4, hy - 1), fill=RED)
    d.point((hx + 4, hy), fill=OUTLINE)
    d.point((hx - 2, hy - 1), fill=RED)
    d.arc([hx - 1, hy + 1, hx + 6, hy + 6], start=10, end=150, fill=OUTLINE, width=1)
    d.polygon([(hx + 4, hy + 4), (hx + 6, hy + 4), (hx + 5, hy + 7)], fill=BONE)
    return img


# ---------------------------------------------------------------- 骨
def bone():
    img = canvas(16, 16)
    d = ImageDraw.Draw(img)
    # 斜めの軸
    d.line([(4, 12), (12, 4)], fill=BONE, width=2)
    d.line([(5, 13), (13, 5)], fill=BONE_D, width=1)
    # 両端のこぶ（2つずつ）
    for cx, cy in [(2, 10), (4, 13), (10, 2), (13, 4)]:
        d.ellipse([cx - 1, cy - 1, cx + 2, cy + 2], fill=BONE)
    d.point((4, 10), fill=WHITE_HOT)
    d.point((12, 2), fill=WHITE_HOT)
    return img


# ---------------------------------------------------------------- 火球
def fireball(frame):
    img = canvas()
    d = ImageDraw.Draw(img)
    # 尾の炎（左へ引く、フレームで揺れる）
    wob = 2 if frame == 0 else -2
    d.polygon([(2, 16 + wob), (16, 8), (18, 16), (16, 24)], fill=RED)
    d.polygon([(6, 16 - wob), (17, 11), (19, 16), (17, 21)], fill=ORANGE)
    d.polygon([(11, 16 + wob), (18, 13), (20, 16), (18, 19)], fill=YELLOW)
    # 炎の舌（上下）
    d.polygon([(14, 9), (20, 3 + wob), (21, 11)], fill=ORANGE)
    d.polygon([(14, 23), (20, 29 - wob), (21, 21)], fill=ORANGE)
    # 本体（右向きの頭）
    d.ellipse([14, 7, 30, 25], fill=ORANGE)
    d.ellipse([17, 10, 28, 22], fill=YELLOW)
    d.ellipse([20, 12, 27, 20], fill=WHITE_HOT)
    # 火の粉
    sparks = [(4, 8), (8, 25), (12, 5)] if frame == 0 else [(5, 24), (9, 7), (13, 27)]
    for x, y in sparks:
        d.point((x, y), fill=YELLOW)
        d.point((x + 1, y), fill=ORANGE)
    return img


# ---------------------------------------------------------------- 宝箱
def chest(opened):
    img = canvas()
    d = ImageDraw.Draw(img)
    if opened:
        # 中からの光（後光）
        for ang_x, ang_y in [(8, 3), (16, 1), (24, 3)]:
            d.line([(16, 13), (ang_x, ang_y)], fill=(252, 222, 130, 140), width=1)
        # 開いた蓋（後ろへ倒れている）
        d.polygon([(4, 15), (5, 6), (27, 6), (28, 15)], fill=WOOD_D)
        d.polygon([(6, 13), (7, 8), (25, 8), (26, 13)], fill=WOOD)
        d.rectangle([14, 6, 18, 13], fill=GOLD)
        d.line([(5, 6), (27, 6)], fill=WOOD_L, width=1)
        # 中身：金貨と宝石の山
        d.ellipse([6, 11, 26, 19], fill=GOLD)
        d.ellipse([9, 10, 23, 16], fill=GOLD_L)
        d.polygon([(12, 12), (14, 9), (16, 12), (14, 14)], fill=RED)
        d.polygon([(19, 13), (21, 11), (23, 13), (21, 15)], fill=(64, 140, 252, 255))
        d.point((14, 10), fill=WHITE_HOT)
    else:
        # 蓋（アーチ型）
        d.pieslice([3, 4, 29, 24], start=180, end=360, fill=WOOD)
        d.rectangle([3, 13, 29, 16], fill=WOOD)
        d.arc([6, 6, 26, 22], start=180, end=360, fill=WOOD_L, width=1)
        # 蓋の金具バンド
        d.rectangle([6, 8, 9, 16], fill=GOLD)
        d.rectangle([23, 8, 26, 16], fill=GOLD)
        d.rectangle([14, 5, 18, 16], fill=GOLD)
    # 箱本体
    d.rectangle([3, 16, 29, 29], fill=WOOD)
    for x in (9, 15, 21):  # 板の継ぎ目
        d.line([(x, 17), (x, 28)], fill=WOOD_D, width=1)
    d.line([(4, 22), (28, 22)], fill=WOOD_D, width=1)
    # 本体の金具
    d.rectangle([3, 16, 29, 18], fill=GOLD)
    d.rectangle([6, 16, 9, 29], fill=GOLD)
    d.rectangle([23, 16, 26, 29], fill=GOLD)
    d.rectangle([3, 27, 29, 29], fill=WOOD_D)
    # 錠前
    if not opened:
        d.rectangle([13, 14, 19, 21], fill=GOLD_L)
        d.ellipse([15, 16, 17, 19], fill=OUTLINE)
        d.rectangle([16, 18, 16, 20], fill=OUTLINE)
    return img


# ---------------------------------------------------------------- トゲ床
def spikes():
    img = canvas()
    d = ImageDraw.Draw(img)
    # 石床
    d.rectangle([0, 24, 31, 31], fill=STONE_D)
    d.rectangle([0, 24, 31, 26], fill=STONE)
    for x in (7, 15, 23):
        d.line([(x, 25), (x, 31)], fill=OUTLINE, width=1)
    d.point((4, 29), fill=STONE_L)
    d.point((19, 28), fill=STONE_L)
    # トゲ4本
    for i, cx in enumerate((4, 12, 20, 28)):
        tip_y = 6 if i % 2 == 0 else 9
        d.polygon([(cx - 4, 25), (cx, tip_y), (cx + 4, 25)], fill=METAL_D)
        d.polygon([(cx - 4, 25), (cx, tip_y), (cx, 25)], fill=METAL)
        d.line([(cx - 1, 22), (cx, tip_y + 3)], fill=(230, 238, 252, 255), width=1)
        d.point((cx, tip_y), fill=WHITE_HOT)
    return img


# ---------------------------------------------------------------- 壊せる壁
def wall_cracked():
    img = canvas()
    d = ImageDraw.Draw(img)
    # 暗い煉瓦（段違い）
    d.rectangle([0, 0, 31, 31], fill=(58, 54, 84, 255))
    row_h = 8
    for row in range(4):
        y0 = row * row_h
        offset = 8 if row % 2 else 0
        for x0 in range(-16 + offset, 32, 16):
            d.rectangle([x0 + 1, y0 + 1, x0 + 15, y0 + row_h - 2],
                        fill=(74, 68, 104, 255))
            d.line([(x0 + 1, y0 + 1), (x0 + 15, y0 + 1)], fill=(98, 92, 132, 255))
    # 大きなひび（中心から放射状に枝分かれ）
    cracks = [
        [(16, 15), (12, 9), (13, 3), (10, 0)],
        [(16, 15), (21, 10), (27, 8), (31, 4)],
        [(16, 15), (22, 19), (26, 26), (25, 31)],
        [(16, 15), (10, 20), (5, 24), (0, 27)],
        [(16, 15), (15, 22), (17, 28), (16, 31)],
        [(12, 9), (6, 7), (2, 9)],
        [(21, 10), (22, 4), (25, 0)],
    ]
    for pts in cracks:
        d.line(pts, fill=(16, 14, 28, 255), width=2)
        # ひびの縁のハイライト（欠け感）
        d.line([(x + 1, y) for x, y in pts], fill=(120, 114, 152, 255), width=1)
    d.ellipse([13, 12, 19, 18], fill=(30, 27, 48, 255))  # 中心の欠け
    return img


# ---------------------------------------------------------------- 旗
def flag():
    img = canvas()
    d = ImageDraw.Draw(img)
    # ポール
    d.rectangle([6, 4, 8, 30], fill=WOOD_D)
    d.line([(7, 5), (7, 29)], fill=WOOD_L, width=1)
    d.ellipse([5, 1, 10, 6], fill=GOLD)  # 先端の球
    d.point((7, 3), fill=GOLD_L)
    # 台座
    d.polygon([(2, 31), (13, 31), (10, 27), (5, 27)], fill=STONE_D)
    d.line([(5, 27), (10, 27)], fill=STONE_L, width=1)
    # 赤い旗（波打つ形、右向き）
    d.polygon([(9, 5), (20, 4), (30, 7), (24, 11), (30, 15), (19, 16), (9, 15)],
              fill=RED)
    d.polygon([(9, 12), (19, 13), (24, 11), (30, 15), (19, 16), (9, 15)], fill=RED_D)
    d.line([(9, 5), (20, 4), (30, 7)], fill=(248, 120, 110, 255), width=1)
    # 紋章（金の月）
    d.ellipse([15, 7, 21, 13], fill=GOLD_L)
    d.ellipse([17, 6, 22, 12], fill=RED)
    return img


# ---------------------------------------------------------------- 木の足場
def platform_wood():
    img = canvas()
    d = ImageDraw.Draw(img)
    # 支え（斜め梁、下部は透過）
    d.line([(4, 13), (14, 22)], fill=WOOD_D, width=3)
    d.line([(28, 13), (18, 22)], fill=WOOD_D, width=3)
    d.rectangle([14, 13, 17, 24], fill=WOOD_D)
    # 板（3枚）
    d.rectangle([0, 5, 31, 13], fill=WOOD)
    d.rectangle([0, 5, 31, 7], fill=WOOD_L)
    for x in (10, 21):
        d.line([(x, 5), (x, 13)], fill=WOOD_D, width=1)
    d.line([(0, 13), (31, 13)], fill=WOOD_D, width=1)
    # 木目と釘
    d.line([(2, 10), (8, 10)], fill=WOOD_D, width=1)
    d.line([(13, 9), (19, 9)], fill=WOOD_D, width=1)
    d.line([(23, 10), (29, 10)], fill=WOOD_D, width=1)
    for x in (3, 15, 28):
        d.point((x, 7), fill=METAL_D)
    return img


SPRITES = [
    ("spider_0", lambda: spider(0)),
    ("spider_1", lambda: spider(1)),
    ("fleaman_0", lambda: fleaman(0)),
    ("fleaman_1", lambda: fleaman(1)),
    ("bone", bone),
    ("fireball_0", lambda: fireball(0)),
    ("fireball_1", lambda: fireball(1)),
    ("chest_closed", lambda: chest(False)),
    ("chest_open", lambda: chest(True)),
    ("spikes", spikes),
    ("wall_cracked", wall_cracked),
    ("flag", flag),
    ("platform_wood", platform_wood),
]


def contact_sheet(images):
    cell_w, cell_h, cols = 160, 170, 4
    rows = (len(images) + cols - 1) // cols
    logo_path = os.path.join(HERE, "title_logo.png")
    logo = Image.open(logo_path).convert("RGBA") if os.path.exists(logo_path) else None
    logo_h = 175 if logo else 0
    sheet = Image.new("RGBA", (cell_w * cols, cell_h * rows + logo_h),
                      (13, 13, 31, 255))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.truetype(
            "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", 15)
    except OSError:
        font = ImageFont.load_default()
    for i, (name, img) in enumerate(images):
        cx = (i % cols) * cell_w
        cy = (i // cols) * cell_h
        scale = 128 // img.width
        big = img.resize((img.width * scale, img.height * scale), Image.NEAREST)
        sheet.alpha_composite(big, (cx + (cell_w - big.width) // 2, cy + 8))
        d.text((cx + 10, cy + cell_h - 26), name, fill=(220, 224, 240, 255),
               font=font)
    if logo:
        ly = cell_h * rows + 10
        sheet.alpha_composite(logo, ((sheet.width - logo.width) // 2, ly))
        d.text((10, ly + logo.height + 2), "title_logo (existing, copied)",
               fill=(220, 224, 240, 255), font=font)
    sheet.convert("RGB").save(os.path.join(HERE, "contact_sheet.png"))


def main():
    images = []
    for name, make in SPRITES:
        images.append((name, save(make(), name)))
        print(name + ".png")
    # タイトルロゴは既存素材をそのままコピー（再生成しない）
    src = os.path.join(HERE, "..", "..", "assets-src", "extras", "title_logo.png")
    if os.path.exists(src):
        shutil.copyfile(src, os.path.join(HERE, "title_logo.png"))
        print("title_logo.png (copied)")
    contact_sheet(images)
    print("contact_sheet.png")


if __name__ == "__main__":
    main()
