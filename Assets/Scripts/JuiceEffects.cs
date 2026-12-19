using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// 演出基盤：パーティクル・ダメージ数字・ヒットストップ・画面フラッシュ。
// すべて静的APIで、呼び出し側は1行で済む。シーン再読み込みでも壊れないよう、
// 常駐ランナー（DontDestroyOnLoad）と静的キャッシュのfake nullチェックを使う。
public static class JuiceEffects
{
    // ---------- 共通：コルーチン実行用の常駐オブジェクト ----------
    private static JuiceRunner runner;

    private static JuiceRunner EnsureRunner()
    {
        if (runner == null)
        {
            GameObject go = new GameObject("JuiceEffectsRunner");
            UnityEngine.Object.DontDestroyOnLoad(go);
            runner = go.AddComponent<JuiceRunner>();
        }
        return runner;
    }

    private class JuiceRunner : MonoBehaviour { }

    // ---------- Burst：四角パーティクルの放射 ----------
    private static Sprite particleSprite;

    private static Sprite GetParticleSprite()
    {
        if (particleSprite != null) return particleSprite;
        Texture2D texture = new Texture2D(8, 8, TextureFormat.RGBA32, false);
        Color32[] pixels = new Color32[64];
        for (int i = 0; i < pixels.Length; i++)
            pixels[i] = new Color32(255, 255, 255, 255);
        texture.SetPixels32(pixels);
        texture.filterMode = FilterMode.Point;
        texture.Apply(false, true); // CPU側コピーを解放
        texture.hideFlags = HideFlags.DontUnloadUnusedAsset;
        particleSprite = Sprite.Create(texture, new Rect(0f, 0f, 8f, 8f),
            new Vector2(0.5f, 0.5f), 32f);
        particleSprite.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return particleSprite;
    }

    // 小さな四角が放射状に飛び、重力で落ちてフェードアウトする
    public static void Burst(Vector3 position, Color color,
        int count = 14, float speed = 3.5f)
    {
        count = Mathf.Clamp(count, 1, 40); // 同時生成数の上限
        speed = Mathf.Clamp(speed, 0.5f, 12f);
        Sprite sprite = GetParticleSprite();
        for (int i = 0; i < count; i++)
        {
            GameObject go = new GameObject("JuiceParticle");
            go.transform.position = position;
            float size = UnityEngine.Random.Range(0.35f, 0.8f);
            go.transform.localScale = new Vector3(size, size, 1f);
            go.transform.rotation =
                Quaternion.Euler(0f, 0f, UnityEngine.Random.Range(0f, 360f));
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 25;
            JuiceParticle piece = go.AddComponent<JuiceParticle>();
            float angle = UnityEngine.Random.Range(0f, Mathf.PI * 2f);
            float power = speed * UnityEngine.Random.Range(0.35f, 1f);
            piece.Init(new Vector2(Mathf.Cos(angle) * power,
                                   Mathf.Sin(angle) * power + speed * 0.35f),
                       color, UnityEngine.Random.Range(0.35f, 0.7f));
        }
    }

    private class JuiceParticle : MonoBehaviour
    {
        private Vector2 velocity;
        private Color baseColor;
        private float life;
        private float elapsed;
        private float spin;
        private SpriteRenderer sr;

        public void Init(Vector2 velocity, Color color, float life)
        {
            this.velocity = velocity;
            baseColor = color;
            this.life = life;
            spin = UnityEngine.Random.Range(-360f, 360f);
            sr = GetComponent<SpriteRenderer>();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= life) { Destroy(gameObject); return; }
            velocity += Vector2.down * (9.8f * Time.deltaTime);
            transform.position += (Vector3)(velocity * Time.deltaTime);
            transform.Rotate(0f, 0f, spin * Time.deltaTime);
            if (sr != null)
            {
                Color c = baseColor;
                c.a = baseColor.a * (1f - elapsed / life);
                sr.color = c;
            }
        }
    }

    // ---------- DamageNumber：浮かび上がる数字 ----------
    private static Font cachedFont;
    private static bool fontTried;

    private static Font GetFont()
    {
        if (fontTried && cachedFont != null) return cachedFont;
        fontTried = true;
        try { cachedFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch (ArgumentException) { cachedFont = null; }
        if (cachedFont == null)
        {
            try { cachedFont = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            catch (ArgumentException) { cachedFont = null; }
        }
        return cachedFont;
    }

    // 数字が浮かび上がって消える。フォントが取れなければ何もしない
    public static void DamageNumber(Vector3 position, int amount, Color color)
    {
        Font font = GetFont();
        if (font == null) return;
        GameObject go = new GameObject("DamageNumber");
        go.transform.position = position + Vector3.up * 0.6f;
        TextMesh text = go.AddComponent<TextMesh>();
        text.text = amount.ToString();
        text.font = font;
        text.fontSize = 64;
        text.characterSize = 0.09f;
        text.anchor = TextAnchor.MiddleCenter;
        text.alignment = TextAlignment.Center;
        text.color = color;
        MeshRenderer meshRenderer = go.GetComponent<MeshRenderer>();
        if (meshRenderer != null)
        {
            meshRenderer.material = font.material;
            meshRenderer.sortingOrder = 30;
        }
        go.AddComponent<JuiceFloatText>().Init(color);
    }

    private class JuiceFloatText : MonoBehaviour
    {
        private Color baseColor;
        private float elapsed;
        private const float Life = 0.8f;
        private TextMesh text;

        public void Init(Color color)
        {
            baseColor = color;
            text = GetComponent<TextMesh>();
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            if (elapsed >= Life) { Destroy(gameObject); return; }
            transform.position += Vector3.up * (1.3f * Time.deltaTime);
            // 最初に少し大きく、後半でフェードアウト
            float pop = elapsed < 0.12f ? 1f + (0.12f - elapsed) * 2.5f : 1f;
            transform.localScale = new Vector3(pop, pop, 1f);
            if (text != null)
            {
                Color c = baseColor;
                float fade = elapsed > Life * 0.5f
                    ? 1f - (elapsed - Life * 0.5f) / (Life * 0.5f) : 1f;
                c.a = baseColor.a * fade;
                text.color = c;
            }
        }
    }

    // ---------- HitStop：一瞬だけ時間を止める ----------
    private static bool hitStopRunning;
    private static float hitStopUntil; // realtime基準の終了時刻

    public static void HitStop(float duration = 0.05f)
    {
        // タイトル/クリア/ゲームオーバー中（timeScale=0）は何もしない
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            return;
        duration = Mathf.Clamp(duration, 0.01f, 0.3f);
        // 連続呼び出しは終了時刻を延ばすだけ（戻し忘れ防止）
        hitStopUntil = Mathf.Max(hitStopUntil,
            Time.realtimeSinceStartup + duration);
        if (hitStopRunning) return;
        hitStopRunning = true;
        EnsureRunner().StartCoroutine(HitStopRoutine());
    }

    private static IEnumerator HitStopRoutine()
    {
        Time.timeScale = 0.05f;
        while (Time.realtimeSinceStartup < hitStopUntil)
        {
            // 途中でクリア/死亡など状態が変わったら、GameManager側の
            // timeScale設定を上書きせずに終了する
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying)
            {
                hitStopRunning = false;
                yield break;
            }
            yield return null;
        }
        hitStopRunning = false;
        if (GameManager.Instance != null && GameManager.Instance.IsPlaying)
            Time.timeScale = 1f;
    }

    // ---------- Flash：画面全体の色フラッシュ ----------
    private static Image flashImage;
    private static int flashToken;

    private static Image EnsureFlashImage()
    {
        if (flashImage != null) return flashImage;
        GameObject canvasGo = new GameObject("JuiceFlashCanvas");
        UnityEngine.Object.DontDestroyOnLoad(canvasGo);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100; // HUDより前面
        GameObject imageGo = new GameObject("Flash");
        imageGo.transform.SetParent(canvasGo.transform, false);
        flashImage = imageGo.AddComponent<Image>();
        flashImage.raycastTarget = false;
        RectTransform rect = flashImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
        flashImage.color = new Color(0f, 0f, 0f, 0f);
        return flashImage;
    }

    // 画面全体を一瞬色づけてフェードアウトする（timeScale=0でも動く）
    public static void Flash(Color color, float duration = 0.25f)
    {
        Image image = EnsureFlashImage();
        if (color.a <= 0f) color.a = 0.45f;
        image.color = color;
        int token = ++flashToken;
        EnsureRunner().StartCoroutine(
            FlashRoutine(color, Mathf.Clamp(duration, 0.05f, 2f), token));
    }

    private static IEnumerator FlashRoutine(Color color, float duration, int token)
    {
        float start = Time.realtimeSinceStartup;
        while (true)
        {
            // 新しいFlashが来たら古いフェードは止める
            if (token != flashToken || flashImage == null) yield break;
            float t = (Time.realtimeSinceStartup - start) / duration;
            if (t >= 1f) break;
            Color c = color;
            c.a = color.a * (1f - t);
            flashImage.color = c;
            yield return null;
        }
        if (flashImage != null)
        {
            Color c = color;
            c.a = 0f;
            flashImage.color = c;
        }
    }
}
