using UnityEngine;

// スプライト連番アニメーション（Animatorを使わない軽量版）。
// LevelBuilderや各敵が生成時にフレームと速度を設定する。
public class SpriteAnimator : MonoBehaviour
{
    private SpriteRenderer spriteRenderer;
    private Sprite[] frames;
    private float fps = 6f;
    private float timer;
    private int index;
    private bool loop = true;
    private bool playing;

    // フレーム列を設定して再生を始める
    public void Play(Sprite[] newFrames, float newFps, bool newLoop = true)
    {
        frames = newFrames;
        fps = Mathf.Max(0.1f, newFps);
        loop = newLoop;
        index = 0;
        timer = 0f;
        playing = frames != null && frames.Length > 0;
        ApplyFrame();
    }

    // 再生を止めて指定フレームで固定する（被弾・構えなど）
    public void Show(Sprite frame)
    {
        playing = false;
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && frame != null)
            spriteRenderer.sprite = frame;
    }

    private void Awake()
    {
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        if (!playing || frames == null || frames.Length < 2) return;
        timer += Time.deltaTime;
        float interval = 1f / fps;
        while (timer >= interval)
        {
            timer -= interval;
            index++;
            if (index >= frames.Length)
            {
                if (loop) index = 0;
                else { index = frames.Length - 1; playing = false; break; }
            }
        }
        ApplyFrame();
    }

    private void ApplyFrame()
    {
        if (spriteRenderer == null)
            spriteRenderer = GetComponent<SpriteRenderer>();
        if (spriteRenderer != null && frames != null && frames[index] != null)
            spriteRenderer.sprite = frames[index];
    }
}
