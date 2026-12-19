#!/usr/bin/env python3
"""
Castlevania-like 2D action: main character sprites (procedural prototype).

C# port notes
-------------
* PIL image coordinates have their origin at the TOP-LEFT, y grows DOWN.
  Unity Texture2D.SetPixel has its origin at the BOTTOM-LEFT, y grows UP.
  When porting, flip every y:  unity_y = height - 1 - pil_y.
  Rectangles/ellipses given as (x0, y0, x1, y1) in PIL become
  (x0, height-1-y1) .. (x1, height-1-y0) in Unity pixel space.
* Only simple primitives are used on purpose so the port is mechanical:
  filled rectangle, filled ellipse, thick line, filled polygon.
  In C# these map to small helper loops over SetPixel with point-in-shape
  tests (rect: range check, ellipse: normalized distance, line: distance
  to segment, polygon: even-odd / scanline fill).
* Colors are plain RGBA tuples; in Unity use Color32(r, g, b, a).
* Sprites face RIGHT. In Unity, flip with SpriteRenderer.flipX or a
  negative x scale for left-facing characters, as the game already does.
* After writing pixels in Unity call texture.Apply(), then
  Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), 32f)
  (64f for the boss if it should occupy the same world height as 2 tiles,
  or keep 32f so the boss is physically twice as tall).
* filterMode = Point (FilterMode.Point) keeps the pixel-art look.
"""
import math
import os

from PIL import Image, ImageDraw, ImageFont

OUT_DIR = os.path.dirname(os.path.abspath(__file__))

# ---------------------------------------------------------------- palette
OUTLINE = (13, 13, 24, 255)
SKIN = (242, 194, 155, 255)
SKIN_SH = (214, 154, 112, 255)
HAIR = (105, 62, 32, 255)
HAIR_DK = (72, 40, 20, 255)
COAT = (38, 78, 178, 255)
COAT_DK = (24, 48, 118, 255)
COAT_LT = (84, 132, 226, 255)
SCARF = (206, 34, 44, 255)
SCARF_DK = (148, 20, 32, 255)
PANTS = (66, 66, 92, 255)
BOOTS = (58, 36, 22, 255)
BELT = (84, 52, 28, 255)
GOLD = (232, 184, 64, 255)
WHIP = (150, 96, 48, 255)
WHIP_LT = (222, 170, 92, 255)
BONE = (238, 236, 220, 255)
BONE_SH = (188, 186, 166, 255)
EYE_RED = (255, 48, 48, 255)
BAT = (104, 62, 168, 255)
BAT_DK = (64, 34, 112, 255)
BAT_LT = (150, 104, 214, 255)
CAPE = (22, 20, 34, 255)
CAPE_LT = (48, 44, 72, 255)
LINING = (168, 24, 40, 255)
LINING_DK = (112, 14, 28, 255)
WHITE_HAIR = (232, 234, 244, 255)
WHITE_HAIR_SH = (168, 174, 198, 255)
SUIT = (36, 34, 54, 255)
WAX = (244, 232, 200, 255)
WAX_SH = (208, 188, 148, 255)
FLAME = (255, 146, 32, 255)
FLAME_IN = (255, 224, 120, 255)
HURT_TINT = (255, 60, 60, 64)


# ------------------------------------------------------------- primitives
def canvas(w, h):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    return img, ImageDraw.Draw(img)


def R(d, x0, y0, x1, y1, color):
    """Filled rectangle, inclusive bounds."""
    d.rectangle([x0, y0, x1, y1], fill=color)


def E(d, x0, y0, x1, y1, color, outline=None):
    """Filled ellipse in bounding box."""
    d.ellipse([x0, y0, x1, y1], fill=color, outline=outline)


def L(d, x0, y0, x1, y1, color, width=1):
    """Thick line segment."""
    d.line([x0, y0, x1, y1], fill=color, width=width)


def P(d, points, color, outline=None):
    """Filled polygon from [(x, y), ...]."""
    d.polygon(points, fill=color, outline=outline)


def limb(d, x0, y0, x1, y1, color, width=3):
    """Outlined limb: dark thick line under a thinner colored line."""
    L(d, x0, y0, x1, y1, OUTLINE, width + 2)
    L(d, x0, y0, x1, y1, color, width)


def tint_hurt(img):
    """Red flash overlay for hurt frames (keeps alpha silhouette)."""
    overlay = Image.new("RGBA", img.size, HURT_TINT)
    alpha = img.split()[3]
    img.alpha_composite(Image.composite(
        overlay, Image.new("RGBA", img.size, (0, 0, 0, 0)), alpha))
    return img


# ----------------------------------------------------------------- player
def draw_player(pose):
    """
    pose keys: bob (body y offset), leg_f / leg_b (foot x offsets),
    leg_lift_f / leg_lift_b, crouch (0/1), arm (mode), whip (0..2 or None),
    lean (head/torso x shift), hurt (bool)
    """
    img, d = canvas(32, 32)
    bob = pose.get("bob", 0)
    crouch = pose.get("crouch", 0)
    lean = pose.get("lean", 0)
    hip_y = 21 + bob + crouch * 4
    shoulder_y = 12 + bob + crouch * 5
    hip_x = 14 + lean
    shoulder_x = 15 + lean

    # back leg, then front leg (dark pants + brown boots)
    for foot_dx, lift, shade in (
            (pose.get("leg_b", -2), pose.get("leg_lift_b", 0), PANTS),
            (pose.get("leg_f", 2), pose.get("leg_lift_f", 0), (84, 84, 112, 255))):
        foot_x = hip_x + foot_dx
        foot_y = 29 - lift
        knee_x = (hip_x + foot_x) // 2 + 1
        knee_y = (hip_y + foot_y) // 2
        limb(d, hip_x, hip_y, knee_x, knee_y, shade, 3)
        limb(d, knee_x, knee_y, foot_x, foot_y - 1, shade, 3)
        R(d, foot_x - 1, foot_y - 1, foot_x + 3, foot_y + 1, OUTLINE)
        R(d, foot_x - 1, foot_y - 1, foot_x + 2, foot_y, BOOTS)

    # coat tail behind the body, flares with crouch / jump
    tail = 2 + crouch * 2 + pose.get("tail", 0)
    P(d, [(hip_x - 3, hip_y - 4), (hip_x + 3, hip_y - 4),
          (hip_x + 2, hip_y + 4), (hip_x - 3 - tail, hip_y + 5),
          (hip_x - 5 - tail, hip_y)], COAT_DK, OUTLINE)

    # torso: blue coat with light chest panel and belt
    P(d, [(shoulder_x - 4, shoulder_y), (shoulder_x + 4, shoulder_y),
          (hip_x + 4, hip_y + 1), (hip_x - 4, hip_y + 1)], COAT, OUTLINE)
    P(d, [(shoulder_x + 1, shoulder_y + 1), (shoulder_x + 4, shoulder_y + 1),
          (hip_x + 4, hip_y), (hip_x + 1, hip_y)], COAT_LT)
    R(d, hip_x - 4, hip_y - 2, hip_x + 4, hip_y - 1, BELT)
    R(d, hip_x + 1, hip_y - 2, hip_x + 3, hip_y - 1, GOLD)

    # back arm (mostly hidden, swings opposite the front arm)
    arm = pose.get("arm", "down")
    back_hand = {"down": (shoulder_x - 5, shoulder_y + 7),
                 "swing": (shoulder_x + 4, shoulder_y + 7),
                 "up": (shoulder_x - 5, shoulder_y - 2)}.get(arm)
    if back_hand:
        limb(d, shoulder_x - 2, shoulder_y + 2, back_hand[0], back_hand[1],
             COAT_DK, 3)
        E(d, back_hand[0] - 1, back_hand[1] - 1,
          back_hand[0] + 1, back_hand[1] + 1, SKIN_SH, OUTLINE)

    # head: skin, brown hair cap + sideburn, eye looking right
    head_x = shoulder_x + 1
    head_y = shoulder_y - 7
    E(d, head_x - 4, head_y, head_x + 4, head_y + 8, SKIN, OUTLINE)
    P(d, [(head_x - 4, head_y + 2), (head_x - 4, head_y),
          (head_x + 2, head_y - 1), (head_x + 5, head_y + 1),
          (head_x + 4, head_y + 2), (head_x + 1, head_y + 1),
          (head_x - 2, head_y + 2)], HAIR)
    R(d, head_x - 4, head_y + 2, head_x - 3, head_y + 6, HAIR_DK)
    if pose.get("hurt"):
        L(d, head_x + 2, head_y + 4, head_x + 4, head_y + 6, OUTLINE, 1)
        L(d, head_x + 4, head_y + 4, head_x + 2, head_y + 6, OUTLINE, 1)
    else:
        R(d, head_x + 3, head_y + 4, head_x + 3, head_y + 5, OUTLINE)

    # red scarf: collar band + tail flowing behind
    scarf_wave = pose.get("scarf", 0)
    P(d, [(shoulder_x - 4, shoulder_y - 1), (shoulder_x - 9, shoulder_y + 1 + scarf_wave),
          (shoulder_x - 10, shoulder_y + 4 + scarf_wave),
          (shoulder_x - 4, shoulder_y + 3)], SCARF_DK, OUTLINE)
    R(d, shoulder_x - 4, shoulder_y - 2, shoulder_x + 4, shoulder_y, SCARF)
    R(d, shoulder_x - 4, shoulder_y - 2, shoulder_x + 4, shoulder_y - 2, OUTLINE)

    # front arm + whip, by pose
    whip = pose.get("whip")
    if whip is None:
        hand = {"down": (shoulder_x + 5, shoulder_y + 7),
                "swing": (shoulder_x - 4, shoulder_y + 7),
                "up": (shoulder_x + 6, shoulder_y - 3)}.get(arm, (shoulder_x + 5, shoulder_y + 7))
        limb(d, shoulder_x + 2, shoulder_y + 2, hand[0], hand[1], COAT, 3)
        E(d, hand[0] - 1, hand[1] - 1, hand[0] + 1, hand[1] + 1, SKIN, OUTLINE)
        # whip handle hanging from the hand
        L(d, hand[0], hand[1], hand[0] + 1, hand[1] + 4, WHIP, 2)
    elif whip == 0:  # wind-up: arm back, whip curled behind
        hand = (shoulder_x - 5, shoulder_y - 3)
        limb(d, shoulder_x + 2, shoulder_y + 2, hand[0], hand[1], COAT, 3)
        E(d, hand[0] - 1, hand[1] - 1, hand[0] + 1, hand[1] + 1, SKIN, OUTLINE)
        pts = [(hand[0], hand[1]), (hand[0] - 5, hand[1] - 3),
               (hand[0] - 8, hand[1] + 1), (hand[0] - 6, hand[1] + 5)]
        for a, b in zip(pts, pts[1:]):
            L(d, a[0], a[1], b[0], b[1], WHIP, 2)
    elif whip == 1:  # strike: arm extended, whip straight ahead
        hand = (shoulder_x + 8, shoulder_y + 2)
        limb(d, shoulder_x + 2, shoulder_y + 2, hand[0], hand[1], COAT, 3)
        E(d, hand[0] - 1, hand[1] - 1, hand[0] + 1, hand[1] + 1, SKIN, OUTLINE)
        pts = [(hand[0], hand[1]), (27, hand[1] - 4), (31, hand[1] - 2)]
        for a, b in zip(pts, pts[1:]):
            L(d, a[0], a[1] + 1, b[0], b[1] + 1, OUTLINE, 3)
            L(d, a[0], a[1], b[0], b[1], WHIP_LT, 2)
    else:  # follow-through: arm down-forward, whip drooping arc
        hand = (shoulder_x + 7, shoulder_y + 6)
        limb(d, shoulder_x + 2, shoulder_y + 2, hand[0], hand[1], COAT, 3)
        E(d, hand[0] - 1, hand[1] - 1, hand[0] + 1, hand[1] + 1, SKIN, OUTLINE)
        pts = [(hand[0], hand[1]), (27, hand[1] + 1), (30, hand[1] + 5),
               (28, hand[1] + 9)]
        for a, b in zip(pts, pts[1:]):
            L(d, a[0], a[1], b[0], b[1], WHIP, 2)

    if pose.get("hurt"):
        img = tint_hurt(img)
    return img


def player_frames():
    frames = {}
    frames["player_idle"] = draw_player({"bob": 0, "leg_f": 2, "leg_b": -3})
    walk = [
        {"bob": 0, "leg_f": 5, "leg_b": -5, "arm": "swing", "scarf": 1},
        {"bob": -1, "leg_f": 1, "leg_b": -1, "leg_lift_b": 2, "arm": "down"},
        {"bob": 0, "leg_f": -5, "leg_b": 5, "arm": "down", "scarf": -1},
        {"bob": -1, "leg_f": -1, "leg_b": 1, "leg_lift_f": 2, "arm": "swing"},
    ]
    for i, pose in enumerate(walk):
        frames[f"player_walk_{i}"] = draw_player(pose)
    frames["player_jump"] = draw_player({
        "bob": -3, "leg_f": 4, "leg_lift_f": 5, "leg_b": -3,
        "leg_lift_b": 7, "arm": "up", "tail": 3, "scarf": 2})
    frames["player_crouch"] = draw_player({
        "crouch": 1, "leg_f": 6, "leg_b": -4, "lean": 1, "scarf": 1})
    for i in range(3):
        frames[f"player_whip_{i}"] = draw_player({
            "whip": i, "leg_f": 4, "leg_b": -4,
            "lean": 1 if i else -1, "scarf": 1 if i else 0})
    frames["player_hurt"] = draw_player({
        "hurt": True, "lean": -2, "leg_f": 3, "leg_b": -4,
        "arm": "up", "scarf": 2})
    return frames


# --------------------------------------------------------------- skeleton
def bone_limb(d, x0, y0, x1, y1, shade=BONE):
    limb(d, x0, y0, x1, y1, shade, 2)
    E(d, x1 - 1, y1 - 1, x1 + 1, y1 + 1, shade, OUTLINE)


def draw_skeleton(pose):
    img, d = canvas(32, 32)
    bob = pose.get("bob", 0)
    lean = pose.get("lean", 0)
    hip_x, hip_y = 14 + lean, 20 + bob
    chest_x, chest_y = 15 + lean, 13 + bob

    # legs: femur + shin, joint dots
    for foot_dx, lift, shade in (
            (pose.get("leg_b", -3), pose.get("leg_lift_b", 0), BONE_SH),
            (pose.get("leg_f", 3), pose.get("leg_lift_f", 0), BONE)):
        foot_x, foot_y = hip_x + foot_dx, 29 - lift
        knee_x, knee_y = (hip_x + foot_x) // 2 + 1, (hip_y + foot_y) // 2
        bone_limb(d, hip_x, hip_y, knee_x, knee_y, shade)
        bone_limb(d, knee_x, knee_y, foot_x, foot_y - 1, shade)
        R(d, foot_x - 1, foot_y, foot_x + 3, foot_y + 1, shade)
        R(d, foot_x - 1, foot_y + 1, foot_x + 3, foot_y + 1, OUTLINE)

    # pelvis + spine + ribs
    R(d, hip_x - 3, hip_y - 2, hip_x + 3, hip_y, BONE)
    R(d, hip_x - 3, hip_y, hip_x + 3, hip_y, OUTLINE)
    L(d, hip_x, hip_y - 2, chest_x, chest_y + 2, BONE, 2)
    for i in range(3):
        ry = chest_y + 1 + i * 2
        L(d, chest_x - 4, ry, chest_x + 4, ry, BONE, 2)
        L(d, chest_x - 4, ry + 1, chest_x + 4, ry + 1, OUTLINE, 1)

    # back arm
    back_hand = pose.get("back_hand", (chest_x - 6, chest_y + 7))
    bone_limb(d, chest_x - 2, chest_y + 1, back_hand[0], back_hand[1], BONE_SH)

    # skull: cranium, jaw, dark eye socket with red eye, teeth gaps
    head_x, head_y = chest_x + 1, chest_y - 8
    E(d, head_x - 5, head_y, head_x + 5, head_y + 8, BONE, OUTLINE)
    R(d, head_x - 2, head_y + 7, head_x + 4, head_y + 9, BONE)
    R(d, head_x - 2, head_y + 9, head_x + 4, head_y + 9, OUTLINE)
    for tx in range(head_x, head_x + 4, 2):
        R(d, tx, head_y + 7, tx, head_y + 8, OUTLINE)
    E(d, head_x + 1, head_y + 3, head_x + 4, head_y + 6, (20, 16, 24, 255))
    R(d, head_x + 2, head_y + 4, head_x + 3, head_y + 5, EYE_RED)
    R(d, head_x - 4, head_y + 4, head_x - 3, head_y + 5, (20, 16, 24, 255))
    L(d, head_x - 3, head_y + 1, head_x - 1, head_y + 3, BONE_SH, 1)

    # front arm (attack reaches forward with claw fingers)
    hand = pose.get("hand", (chest_x + 6, chest_y + 7))
    bone_limb(d, chest_x + 2, chest_y + 1, hand[0], hand[1], BONE)
    if pose.get("attack"):
        for dy in (-2, 0, 2):
            L(d, hand[0], hand[1], hand[0] + 4, hand[1] + dy, BONE, 1)

    if pose.get("hurt"):
        img = tint_hurt(img)
    return img


def skeleton_frames():
    frames = {}
    walk = [
        {"leg_f": 5, "leg_b": -5, "hand": (19, 20), "back_hand": (11, 20)},
        {"bob": -1, "leg_f": 1, "leg_b": -1, "leg_lift_b": 2},
        {"leg_f": -5, "leg_b": 5, "hand": (11, 20), "back_hand": (19, 20)},
        {"bob": -1, "leg_f": -1, "leg_b": 1, "leg_lift_f": 2},
    ]
    for i, pose in enumerate(walk):
        frames[f"skeleton_walk_{i}"] = draw_skeleton(pose)
    frames["skeleton_attack"] = draw_skeleton({
        "attack": True, "lean": 2, "leg_f": 5, "leg_b": -4,
        "hand": (25, 14), "back_hand": (8, 19)})
    frames["skeleton_hurt"] = draw_skeleton({
        "hurt": True, "lean": -2, "leg_f": 3, "leg_b": -4,
        "hand": (18, 12), "back_hand": (7, 15)})
    return frames


# -------------------------------------------------------------------- bat
def draw_bat(flap):
    """flap: 0 wings up, 1 mid-up, 2 wings down, 3 mid-down."""
    img, d = canvas(32, 32)
    bob = [1, 0, -1, 0][flap]
    cx, cy = 16, 15 + bob
    wing_tip_y = [3, 8, 23, 14][flap]
    wing_mid_y = [7, 10, 19, 13][flap]

    # wings behind body: scalloped membrane polygons, left then right
    for side in (-1, 1):
        tip_x = cx + side * 13
        mid_x = cx + side * 9
        P(d, [(cx + side * 3, cy - 2), (mid_x, wing_mid_y - 3),
              (tip_x, wing_tip_y), (tip_x - side * 2, wing_tip_y + 6),
              (mid_x, wing_mid_y + 4), (cx + side * 5, cy + 3),
              (cx + side * 3, cy + 2)], BAT_DK, OUTLINE)
        L(d, cx + side * 3, cy - 2, tip_x, wing_tip_y, BAT_LT, 1)
        L(d, cx + side * 3, cy, mid_x, wing_mid_y + 3, BAT, 1)

    # body, belly, ears, face
    E(d, cx - 5, cy - 5, cx + 5, cy + 6, BAT, OUTLINE)
    E(d, cx - 3, cy + 1, cx + 3, cy + 6, BAT_LT)
    P(d, [(cx - 4, cy - 4), (cx - 5, cy - 9), (cx - 1, cy - 6)], BAT_DK, OUTLINE)
    P(d, [(cx + 4, cy - 4), (cx + 5, cy - 9), (cx + 1, cy - 6)], BAT_DK, OUTLINE)
    R(d, cx - 3, cy - 2, cx - 2, cy - 1, EYE_RED)
    R(d, cx + 2, cy - 2, cx + 3, cy - 1, EYE_RED)
    P(d, [(cx - 2, cy + 2), (cx - 1, cy + 2), (cx - 2, cy + 4)], BONE)
    P(d, [(cx + 2, cy + 2), (cx + 1, cy + 2), (cx + 2, cy + 4)], BONE)
    # little feet
    L(d, cx - 2, cy + 6, cx - 3, cy + 8, BAT_DK, 2)
    L(d, cx + 2, cy + 6, cx + 3, cy + 8, BAT_DK, 2)
    return img


def bat_frames():
    return {f"bat_flap_{i}": draw_bat(i) for i in range(4)}


# ------------------------------------------------------------------- boss
def draw_boss(pose):
    img, d = canvas(64, 64)
    bob = pose.get("bob", 0)
    sway = pose.get("sway", 0)
    jump = pose.get("jump", 0)
    lean = pose.get("lean", 0)
    cx = 32 + lean
    shoulder_y = 22 + bob
    hip_y = 40 + bob
    foot_y = 60 - jump * 8

    # cape: big black silhouette, red lining visible at the front edges
    spread = 20 + jump * 6
    P(d, [(cx - 8, shoulder_y - 2), (cx + 8, shoulder_y - 2),
          (cx + spread, foot_y + 2), (cx + 10 + sway, foot_y + 2),
          (cx, foot_y - 2), (cx - 12 + sway, foot_y + 2),
          (cx - spread, foot_y + 2)], CAPE, OUTLINE)
    P(d, [(cx + 5, shoulder_y), (cx + 10, shoulder_y + 4),
          (cx + spread - 3, foot_y + 1), (cx + 9 + sway, foot_y + 1),
          (cx + 5, hip_y)], LINING)
    P(d, [(cx - 5, shoulder_y), (cx - 10, shoulder_y + 4),
          (cx - spread + 3, foot_y + 1), (cx - 11 + sway, foot_y + 1),
          (cx - 5, hip_y)], LINING_DK)
    L(d, cx - spread + 4, foot_y - 8, cx - 10, shoulder_y + 6, CAPE_LT, 2)

    # legs under the cape (visible when jumping / at the hem)
    for foot_dx, shade in ((-6, SUIT), (6, (48, 46, 70, 255))):
        foot_x = cx + foot_dx + (jump * foot_dx // 2)
        limb(d, cx + foot_dx // 2, hip_y, foot_x, foot_y - 2, shade, 5)
        R(d, foot_x - 2, foot_y - 2, foot_x + 5, foot_y + 1, OUTLINE)
        R(d, foot_x - 2, foot_y - 2, foot_x + 4, foot_y, (30, 24, 36, 255))

    # torso: dark suit, white shirt V, red gem brooch, gold chain
    P(d, [(cx - 8, shoulder_y), (cx + 8, shoulder_y),
          (cx + 6, hip_y + 2), (cx - 6, hip_y + 2)], SUIT, OUTLINE)
    P(d, [(cx - 3, shoulder_y), (cx + 3, shoulder_y), (cx, hip_y - 4)],
      (238, 238, 244, 255))
    E(d, cx - 2, shoulder_y + 3, cx + 2, shoulder_y + 7, EYE_RED, OUTLINE)
    L(d, cx - 7, shoulder_y + 2, cx - 2, shoulder_y + 5, GOLD, 1)
    L(d, cx + 7, shoulder_y + 2, cx + 2, shoulder_y + 5, GOLD, 1)
    R(d, cx - 6, hip_y - 1, cx + 6, hip_y + 1, (20, 18, 30, 255))
    R(d, cx - 2, hip_y - 1, cx + 2, hip_y + 1, GOLD)

    # arms: idle hangs / raised when jumping, clawed pale hands
    if jump:
        hands = [(cx - 15, shoulder_y - 4), (cx + 15, shoulder_y - 4)]
    elif pose.get("raise"):
        hands = [(cx - 12, hip_y), (cx + 14, shoulder_y - 2)]
    else:
        hands = [(cx - 12, hip_y + 4), (cx + 12, hip_y + 4)]
    for sx, hand in ((cx - 7, hands[0]), (cx + 7, hands[1])):
        limb(d, sx, shoulder_y + 3, hand[0], hand[1], CAPE_LT, 5)
        E(d, hand[0] - 2, hand[1] - 2, hand[0] + 2, hand[1] + 2, SKIN, OUTLINE)
        for dx in (-2, 0, 2):
            L(d, hand[0] + dx, hand[1] + 2, hand[0] + dx, hand[1] + 5, SKIN, 1)

    # high collar behind the head, red inside
    P(d, [(cx - 9, shoulder_y + 2), (cx - 11, shoulder_y - 12),
          (cx - 4, shoulder_y - 6), (cx + 4, shoulder_y - 6),
          (cx + 11, shoulder_y - 12), (cx + 9, shoulder_y + 2)],
      CAPE, OUTLINE)
    P(d, [(cx - 8, shoulder_y), (cx - 9, shoulder_y - 9),
          (cx - 4, shoulder_y - 5), (cx - 4, shoulder_y)], LINING)
    P(d, [(cx + 8, shoulder_y), (cx + 9, shoulder_y - 9),
          (cx + 4, shoulder_y - 5), (cx + 4, shoulder_y)], LINING)

    # head: pale face, long white hair framing it, red eyes, fangs
    head_y = shoulder_y - 16
    E(d, cx - 6, head_y, cx + 6, head_y + 13, (240, 214, 196, 255), OUTLINE)
    P(d, [(cx - 7, head_y + 6), (cx - 7, head_y - 1), (cx - 2, head_y - 3),
          (cx + 4, head_y - 3), (cx + 7, head_y), (cx + 7, head_y + 6),
          (cx + 4, head_y + 3), (cx + 1, head_y + 5), (cx - 2, head_y + 3),
          (cx - 5, head_y + 5)], WHITE_HAIR)
    R(d, cx - 7, head_y + 4, cx - 5, head_y + 15, WHITE_HAIR_SH)
    R(d, cx + 5, head_y + 4, cx + 7, head_y + 15, WHITE_HAIR_SH)
    if pose.get("hurt"):
        L(d, cx + 2, head_y + 7, cx + 5, head_y + 10, OUTLINE, 1)
        L(d, cx + 5, head_y + 7, cx + 2, head_y + 10, OUTLINE, 1)
    else:
        R(d, cx + 3, head_y + 7, cx + 4, head_y + 8, EYE_RED)
        R(d, cx - 4, head_y + 7, cx - 3, head_y + 8, EYE_RED)
        L(d, cx + 2, head_y + 6, cx + 5, head_y + 7, OUTLINE, 1)
    P(d, [(cx + 1, head_y + 12), (cx + 3, head_y + 12), (cx + 2, head_y + 15)],
      BONE)
    L(d, cx - 2, head_y + 12, cx + 4, head_y + 12, (120, 60, 60, 255), 1)

    if pose.get("hurt"):
        img = tint_hurt(img)
    return img


def boss_frames():
    return {
        "boss_idle_0": draw_boss({"bob": 0, "sway": 0}),
        "boss_idle_1": draw_boss({"bob": -1, "sway": 2, "raise": True}),
        "boss_jump": draw_boss({"bob": -2, "jump": 1, "sway": -2}),
        "boss_hurt": draw_boss({"hurt": True, "lean": -3, "sway": 3}),
    }


# ----------------------------------------------------------------- candle
def draw_candle(frame):
    img, d = canvas(32, 32)
    sway = -1 if frame == 0 else 1
    flame_h = 8 if frame == 0 else 7

    # soft glow (semi-transparent, survives on dark backgrounds)
    E(d, 11, 2, 21, 14, (255, 190, 80, 80))

    # stand: gold dish + stem + foot
    P(d, [(8, 24), (24, 24), (21, 27), (11, 27)], GOLD, OUTLINE)
    R(d, 15, 25, 17, 29, (176, 132, 40, 255))
    P(d, [(10, 30), (22, 30), (20, 31), (12, 31)], GOLD, OUTLINE)

    # wax body with drip and shading
    R(d, 12, 13, 20, 24, WAX)
    R(d, 12, 13, 20, 13, OUTLINE)
    R(d, 12, 13, 13, 24, OUTLINE)
    R(d, 19, 13, 20, 24, WAX_SH)
    R(d, 20, 13, 20, 24, OUTLINE)
    P(d, [(14, 13), (16, 13), (15, 18)], WAX)
    R(d, 15, 14, 15, 17, WAX_SH)
    R(d, 15, 11, 16, 13, OUTLINE)  # wick

    # flame: outer teardrop + bright core, leaning with the sway
    fx = 16 + sway
    P(d, [(fx - 3, 11), (fx + sway, 11 - flame_h), (fx + 3, 11),
          (fx + 2, 13), (fx - 2, 13)], FLAME)
    P(d, [(fx - 1, 11), (fx + sway, 13 - flame_h), (fx + 2, 11),
          (fx + 1, 13), (fx - 1, 13)], FLAME_IN)
    return img


def candle_frames():
    return {"candle_0": draw_candle(0), "candle_1": draw_candle(1)}


# ------------------------------------------------------------ contact sheet
def contact_sheet(groups, path):
    """groups: [(label, {name: image}), ...]; dark bg, 4x nearest, labels."""
    scale = 4
    pad = 10
    label_h = 14
    row_h = []
    width = 0
    for _label, frames in groups:
        cell_w = max(im.width for im in frames.values()) * scale + pad
        cell_h = max(im.height for im in frames.values()) * scale + label_h + pad
        row_h.append(cell_h)
        width = max(width, pad + cell_w * len(frames))
    height = pad + sum(row_h)
    sheet = Image.new("RGBA", (width, height), (10, 10, 36, 255))
    d = ImageDraw.Draw(sheet)
    try:
        font = ImageFont.load_default()
    except Exception:
        font = None
    y = pad
    for (label, frames), cell_h in zip(groups, row_h):
        x = pad
        for name, im in frames.items():
            big = im.resize((im.width * scale, im.height * scale),
                            Image.NEAREST)
            sheet.alpha_composite(big, (x, y))
            d.text((x, y + im.height * scale + 2), name,
                   fill=(220, 224, 255, 255), font=font)
            x += im.width * scale + pad
        y += cell_h
    sheet.convert("RGB").save(path)
    return path


def main():
    groups = [
        ("player", player_frames()),
        ("skeleton", skeleton_frames()),
        ("bat", bat_frames()),
        ("boss", boss_frames()),
        ("candle", candle_frames()),
    ]
    written = []
    for _label, frames in groups:
        for name, im in frames.items():
            path = os.path.join(OUT_DIR, name + ".png")
            im.save(path)
            written.append(path)
    sheet = contact_sheet(groups, os.path.join(OUT_DIR, "contact_sheet.png"))
    for path in written + [sheet]:
        print(os.path.basename(path))
    print(f"{len(written)} sprites + contact sheet")


if __name__ == "__main__":
    main()
