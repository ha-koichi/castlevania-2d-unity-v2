using System.Collections;
using UnityEngine;

// 一回限りのエフェクト再生（爆発・魂・土煙など）。
// 敵の死亡やジャンプ・着地から静的メソッドで呼ぶ。
public class EffectPlayer : MonoBehaviour
{
    // 連番フレームをその場で再生して消える。riseで上昇量を指定できる
    public static void Play(string prefix, int frameCount, Vector3 position,
        float duration, float scale = 1f, float rise = 0f, int sortingOrder = 20)
    {
        Sprite[] frames = AssetFactory.Frames(prefix, frameCount);
        if (frames.Length == 0 || frames[0] == null) return;
        GameObject go = new GameObject("Effect_" + prefix);
        go.transform.position = position;
        go.transform.localScale = Vector3.one * scale;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingOrder = sortingOrder;
        EffectPlayer player = go.AddComponent<EffectPlayer>();
        player.StartCoroutine(player.Animate(go, sr, frames, duration, rise));
    }

    private IEnumerator Animate(GameObject go, SpriteRenderer sr,
        Sprite[] frames, float duration, float rise)
    {
        Vector3 start = go.transform.position;
        float elapsed = 0f;
        while (elapsed < duration && go != null)
        {
            float rate = elapsed / duration;
            int index = Mathf.Min(frames.Length - 1,
                Mathf.FloorToInt(rate * frames.Length));
            if (frames[index] != null) sr.sprite = frames[index];
            go.transform.position = start + Vector3.up * (rise * rate);
            Color c = sr.color;
            c.a = 1f - rate * rate;
            sr.color = c;
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (go != null) Destroy(go);
    }
}
