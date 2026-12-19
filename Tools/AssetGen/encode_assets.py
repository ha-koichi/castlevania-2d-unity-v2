#!/usr/bin/env python3
"""生成PNGを Assets/Scripts/AssetData.cs へ埋め込むエンコーダ。

GitHub連携ではPNG（バイナリ）を直接送れないため、スプライトは
RGBAピクセル列をdeflate圧縮＋Base64化したテキストとしてリポジトリに置き、
実行時に AssetFactory が Texture2D へ復元する。

使い方:
  1. backgrounds_gen.py / characters_gen.py / extras_gen.py を実行してPNGを作る
     （各スクリプトと同じフォルダに出力される）
  2. このスクリプトにPNGのあるフォルダを渡す:
       python3 encode_assets.py <pngフォルダ> [<pngフォルダ> ...]
     AssetData.cs がカレントフォルダに出力されるので、
     Assets/Scripts/AssetData.cs へ上書きコピーする。

背景（bg_*）は色数を256色に落としてから圧縮する（容量対策）。
title_logo はタイトル画面未実装のため埋め込まない。
"""
import base64
import glob
import os
import sys
import zlib

from PIL import Image

SKIP = {"contact_sheet", "title_logo"}


def encode(path):
    im = Image.open(path).convert("RGBA")
    name = os.path.splitext(os.path.basename(path))[0]
    if name.startswith("bg_"):
        im = im.quantize(colors=256, method=Image.FASTOCTREE).convert("RGBA")
    raw = im.tobytes()  # 左上原点・行優先。C#側で上下反転する
    comp = zlib.compress(raw, 9)[2:-4]  # zlibヘッダ/ Adlerを除いた生deflate
    b64 = base64.b64encode(comp).decode()
    return name, im.width, im.height, b64


def main():
    folders = sys.argv[1:]
    if not folders:
        print(__doc__)
        return 1
    entries = {}
    for folder in folders:
        for path in sorted(glob.glob(os.path.join(folder, "*.png"))):
            name = os.path.splitext(os.path.basename(path))[0]
            if name in SKIP:
                continue
            entries[name] = encode(path)
    lines = [
        "// 自動生成ファイル。手で編集しないこと。",
        "// Tools/AssetGen/ の生成スクリプトでPNGを作り、encode_assets.py で再生成する。",
        "// 形式: \"幅x高さ:Base64(deflate圧縮したRGBAピクセル列・左上原点)\"",
        "using System.Collections.Generic;",
        "",
        "public static class AssetData",
        "{",
        "    public static readonly Dictionary<string, string> Sprites =",
        "        new Dictionary<string, string>",
        "    {",
    ]
    for name in sorted(entries):
        _, w, h, b64 = entries[name]
        lines.append(f'        {{ "{name}", "{w}x{h}:{b64}" }},')
    lines += ["    };", "}", ""]
    out = "AssetData.cs"
    with open(out, "w", encoding="utf-8") as f:
        f.write("\n".join(lines))
    print(f"{out}: {len(entries)} sprites, {os.path.getsize(out)} bytes")
    return 0


if __name__ == "__main__":
    sys.exit(main())
