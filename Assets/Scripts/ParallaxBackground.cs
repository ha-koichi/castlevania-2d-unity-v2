using UnityEngine;

// 多重スクロール背景。960x320（30x10ユニット）の層を横に3枚並べ、
// カメラ移動に対して層ごとに違う割合で追従させる。
// LevelBuilderがステージごとに層構成を決めて生成する。
public class ParallaxBackground : MonoBehaviour
{
    private class Layer
    {
        public Transform[] copies;
        public float factor; // 0=カメラに固定、1=ワールドに固定
    }

    private const float LayerWidth = 30f; // 960px / 32ppu
    private readonly System.Collections.Generic.List<Layer> layers =
        new System.Collections.Generic.List<Layer>();
    private Transform cameraTransform;

    // 層を1枚追加する（tintで明るさ・色味を調整できる）
    public void AddLayer(string spriteName, float factor, int sortingOrder, Color tint)
    {
        Sprite sprite = AssetFactory.Get(spriteName);
        if (sprite == null) return;
        Layer layer = new Layer { factor = factor, copies = new Transform[3] };
        for (int i = 0; i < 3; i++)
        {
            GameObject go = new GameObject(spriteName + "_" + i);
            go.transform.SetParent(transform, false);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = sortingOrder;
            sr.color = tint;
            layer.copies[i] = go.transform;
        }
        layers.Add(layer);
    }

    private void LateUpdate()
    {
        if (cameraTransform == null)
        {
            if (Camera.main == null) return;
            cameraTransform = Camera.main.transform;
        }
        float camX = cameraTransform.position.x;
        foreach (Layer layer in layers)
        {
            // factorが小さい層ほどカメラに付いてくる＝遠く見える
            float center = camX * (1f - layer.factor);
            float shift = Mathf.Round((camX - center) / LayerWidth) * LayerWidth;
            for (int i = 0; i < layer.copies.Length; i++)
            {
                float x = center + shift + (i - 1) * LayerWidth;
                layer.copies[i].position = new Vector3(x, 0f, 0f);
            }
        }
    }
}
