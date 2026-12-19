using UnityEngine;
using UnityEngine.UI;

// HUD表示：スコア・タイマー・ステージ名・HPバー・メッセージを更新する
public class HUDManager : MonoBehaviour
{
    public Text scoreText;   // スコア表示
    public Text timerText;   // 残り時間表示
    public Text stageText;   // ステージ名表示
    public Text messageText; // クリア／ゲームオーバー表示
    public Image hpFill;     // HPバーのフィル部分

    // v2: Inspector未設定でもPlay時にHUDを自動生成する（Canvas/Text/HPバーを作る）
    private void Awake()
    {
        EnsureHUD();
    }

    private void Start()
    {
        Refresh();
    }

    // 未設定の表示項目があればCanvasごと作る。設定済みの項目はそのまま使う
    private void EnsureHUD()
    {
        if (scoreText != null && timerText != null && stageText != null
            && messageText != null && hpFill != null) return;

        GameObject canvasGo = new GameObject("HUD Canvas (auto)");
        canvasGo.transform.SetParent(transform, false);
        Canvas canvas = canvasGo.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();

        if (scoreText == null)
            scoreText = MakeText(canvasGo.transform, "ScoreText",
                new Vector2(10f, -10f), TextAnchor.UpperLeft, "SCORE 0");
        if (timerText == null)
            timerText = MakeText(canvasGo.transform, "TimerText",
                new Vector2(-10f, -10f), TextAnchor.UpperRight, "TIME 0");
        if (stageText == null)
            stageText = MakeText(canvasGo.transform, "StageText",
                new Vector2(0f, -10f), TextAnchor.UpperCenter, "STAGE 1");
        if (messageText == null)
            messageText = MakeText(canvasGo.transform, "MessageText",
                new Vector2(0f, -80f), TextAnchor.UpperCenter, "");
        if (hpFill == null)
            hpFill = MakeHPBar(canvasGo.transform);
    }

    private static Text MakeText(Transform parent, string name,
        Vector2 anchoredPos, TextAnchor alignment, string defaultText)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = defaultText;
        text.font = GetBuiltinFont();
        text.fontSize = 20;
        text.color = Color.white;
        text.alignment = alignment;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(300f, 30f);
        return text;
    }

    // Unity 2022.2以降は組み込みフォント名がLegacyRuntime.ttf（旧Arial.ttfは例外になる）
    private static Font GetBuiltinFont()
    {
        try { return Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch (System.ArgumentException) { }
        try { return Resources.GetBuiltinResource<Font>("Arial.ttf"); }
        catch (System.ArgumentException) { return null; }
    }

    private static Image MakeHPBar(Transform parent)
    {
        GameObject bg = new GameObject("HPBar");
        bg.transform.SetParent(parent, false);
        Image bgImage = bg.AddComponent<Image>();
        Sprite frame = AssetFactory.Get("hp_frame");
        if (frame != null) bgImage.sprite = frame;
        else bgImage.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        RectTransform bgRect = bg.GetComponent<RectTransform>();
        bgRect.anchorMin = new Vector2(0f, 1f);
        bgRect.anchorMax = new Vector2(0f, 1f);
        bgRect.pivot = new Vector2(0f, 1f);
        bgRect.anchoredPosition = new Vector2(10f, -50f);
        bgRect.sizeDelta = new Vector2(200f, 20f);

        GameObject fill = new GameObject("HPFill");
        fill.transform.SetParent(bg.transform, false);
        Image fillImage = fill.AddComponent<Image>();
        fillImage.color = Color.red;
        fillImage.type = Image.Type.Filled;
        fillImage.fillMethod = Image.FillMethod.Horizontal;
        RectTransform fillRect = fill.GetComponent<RectTransform>();
        fillRect.anchorMin = Vector2.zero;
        fillRect.anchorMax = Vector2.one;
        // hp_frameの枠の内側に収める
        fillRect.offsetMin = new Vector2(6f, 4f);
        fillRect.offsetMax = new Vector2(-6f, -4f);
        return fillImage;
    }

    // GameManagerの状態をUIへ反映する（未設定の項目があっても落ちない）
    public void Refresh()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;
        if (scoreText != null) scoreText.text = "SCORE " + gm.score;
        if (timerText != null) timerText.text = "TIME " + Mathf.CeilToInt(gm.timeLeft);
        if (stageText != null) stageText.text = "STAGE " + gm.stageNumber;
        if (hpFill != null)
            hpFill.fillAmount = gm.maxHp > 0 ? (float)gm.hp / gm.maxHp : 0f;
        if (messageText == null) return;
        if (gm.IsGameOver) messageText.text = "GAME OVER";
        else if (gm.IsStageCleared) messageText.text = "STAGE CLEAR";
        else messageText.text = "";
    }
}
