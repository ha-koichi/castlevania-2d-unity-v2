using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEngine;

// アセットパックのスプライト生成係。
// AssetData.cs に埋め込まれた圧縮ピクセル列（81点）を実行時に復元して
// Sprite化する。生成元PNGと生成スクリプトは Tools/AssetGen/ にある。
// 使い方: AssetFactory.Get("player_idle") / AssetFactory.Frames("bat_flap", 4)
public static class AssetFactory
{
    private static readonly Dictionary<string, Sprite> Cache =
        new Dictionary<string, Sprite>();
    private static readonly Dictionary<string, Sprite[]> FramesCache =
        new Dictionary<string, Sprite[]>();

    // 名前でスプライトを取得する（なければnull。呼び出し側で代替表示する）
    public static Sprite Get(string name)
    {
        Sprite cached;
        // 破棄済み（fake null）なら作り直す
        if (Cache.TryGetValue(name, out cached) && cached != null) return cached;
        string data;
        if (!AssetData.Sprites.TryGetValue(name, out data)) return null;
        Sprite sprite = Decode(name, data);
        Cache[name] = sprite;
        return sprite;
    }

    // 連番フレームを取得する（例: Frames("skeleton_walk", 4) → _0〜_3）
    public static Sprite[] Frames(string prefix, int count)
    {
        string key = prefix + ":" + count;
        Sprite[] cached;
        if (FramesCache.TryGetValue(key, out cached)
            && cached.Length > 0 && cached[0] != null)
            return cached;
        Sprite[] frames = new Sprite[count];
        for (int i = 0; i < count; i++)
            frames[i] = Get(prefix + "_" + i);
        FramesCache[key] = frames;
        return frames;
    }

    // "幅x高さ:Base64(deflate圧縮RGBA・左上原点)" をSpriteへ復元する
    private static Sprite Decode(string name, string data)
    {
        int colon = data.IndexOf(':');
        string[] size = data.Substring(0, colon).Split('x');
        int width = int.Parse(size[0]);
        int height = int.Parse(size[1]);
        byte[] compressed = Convert.FromBase64String(data.Substring(colon + 1));
        byte[] raw = new byte[width * height * 4];
        using (MemoryStream input = new MemoryStream(compressed))
        using (DeflateStream deflate = new DeflateStream(input, CompressionMode.Decompress))
        {
            int offset = 0;
            while (offset < raw.Length)
            {
                int read = deflate.Read(raw, offset, raw.Length - offset);
                if (read <= 0) break;
                offset += read;
            }
        }

        // PNGは左上原点、Texture2Dは左下原点なので行を上下反転して詰める
        Color32[] pixels = new Color32[width * height];
        for (int y = 0; y < height; y++)
        {
            int srcRow = (height - 1 - y) * width * 4;
            int dstRow = y * width;
            for (int x = 0; x < width; x++)
            {
                int i = srcRow + x * 4;
                pixels[dstRow + x] = new Color32(raw[i], raw[i + 1], raw[i + 2], raw[i + 3]);
            }
        }

        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.name = name;
        // 背景は滑らかに、ドット絵はそのままの質感で
        texture.filterMode = name.StartsWith("bg_") ? FilterMode.Bilinear : FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;
        texture.SetPixels32(pixels);
        texture.Apply(false, true); // CPU側コピーを解放
        texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
        // 32px = 1ユニット（ボス64pxは2ユニット、背景960x320は30x10ユニット）
        Sprite sprite = Sprite.Create(texture, new Rect(0f, 0f, width, height),
            new Vector2(0.5f, 0.5f), 32f);
        sprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return sprite;
    }
}
