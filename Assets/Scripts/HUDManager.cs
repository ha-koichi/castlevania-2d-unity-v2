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

    // 大拡張パックで追加した自動生成UI
    private Text heartsText;       // ハート弾薬＋サブウェポン表示
    private Text centerText;       // 画面中央の一時メッセージ
    private GameObject overlay;    // タイトル／クリア／ゲームオーバー画面
    private Image overlayLogo;     // タイトルロゴ
    private Text overlayTitle;     // オーバーレイ見出し
    private Text overlayBody;      // オーバーレイ本文
    private GameObject bossBarRoot; // ボスHPバー
    private Image bossFill;
    private string lastOverlayKey = ""; // オーバーレイ文の再設定防止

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
            && messageText != null && hpFill != null && overlay != null) return;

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
        MakeExtraUI(canvasGo.transform);
    }

    // ハート表示・中央メッセージ・オーバーレイ・ボスHPバーを作る
    private void MakeExtraUI(Transform parent)
    {
        if (overlay != null) return;
        heartsText = MakeText(parent, "HeartsText",
            new Vector2(10f, -80f), TextAnchor.UpperLeft, "");
        centerText = MakeText(parent, "CenterText",
            new Vector2(0f, -140f), TextAnchor.UpperCenter, "");
        centerText.fontSize = 24;
        centerText.color = new Color(1f, 0.9f, 0.55f);

        // ボスHPバー（画面上部中央）
        bossBarRoot = new GameObject("BossBar");
        bossBarRoot.transform.SetParent(parent, false);
        Image bossBg = bossBarRoot.AddComponent<Image>();
        Sprite frame = AssetFactory.Get("hp_frame");
        if (frame != null) bossBg.sprite = frame;
        else bossBg.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
        RectTransform bossRect = bossBarRoot.GetComponent<RectTransform>();
        bossRect.anchorMin = new Vector2(0.5f, 1f);
        bossRect.anchorMax = new Vector2(0.5f, 1f);
        bossRect.pivot = new Vector2(0.5f, 1f);
        bossRect.anchoredPosition = new Vector2(0f, -46f);
        bossRect.sizeDelta = new Vector2(360f, 22f);
        GameObject bossFillGo = new GameObject("BossFill");
        bossFillGo.transform.SetParent(bossBarRoot.transform, false);
        bossFill = bossFillGo.AddComponent<Image>();
        bossFill.color = new Color(0.75f, 0.15f, 0.6f);
        bossFill.type = Image.Type.Filled;
        bossFill.fillMethod = Image.FillMethod.Horizontal;
        RectTransform bossFillRect = bossFillGo.GetComponent<RectTransform>();
        bossFillRect.anchorMin = Vector2.zero;
        bossFillRect.anchorMax = Vector2.one;
        bossFillRect.offsetMin = new Vector2(6f, 4f);
        bossFillRect.offsetMax = new Vector2(-6f, -4f);
        bossBarRoot.SetActive(false);

        // オーバーレイ（タイトル等）
        overlay = new GameObject("Overlay");
        overlay.transform.SetParent(parent, false);
        Image overlayBg = overlay.AddComponent<Image>();
        overlayBg.color = new Color(0.02f, 0.02f, 0.08f, 0.82f);
        RectTransform overlayRect = overlay.GetComponent<RectTransform>();
        overlayRect.anchorMin = Vector2.zero;
        overlayRect.anchorMax = Vector2.one;
        overlayRect.offsetMin = Vector2.zero;
        overlayRect.offsetMax = Vector2.zero;

        GameObject logoGo = new GameObject("TitleLogo");
        logoGo.transform.SetParent(overlay.transform, false);
        overlayLogo = logoGo.AddComponent<Image>();
        Sprite logo = AssetFactory.Get("title_logo");
        if (logo != null) overlayLogo.sprite = logo;
        overlayLogo.preserveAspect = true;
        RectTransform logoRect = logoGo.GetComponent<RectTransform>();
        logoRect.anchorMin = new Vector2(0.5f, 0.5f);
        logoRect.anchorMax = new Vector2(0.5f, 0.5f);
        logoRect.pivot = new Vector2(0.5f, 0.5f);
        logoRect.anchoredPosition = new Vector2(0f, 130f);
        logoRect.sizeDelta = new Vector2(640f, 160f);

        overlayTitle = MakeText(overlay.transform, "OverlayTitle",
            new Vector2(0f, -40f), TextAnchor.MiddleCenter, "");
        overlayTitle.fontSize = 44;
        overlayTitle.color = new Color(1f, 0.88f, 0.5f);
        RectTransform titleRect = overlayTitle.GetComponent<RectTransform>();
        titleRect.anchorMin = new Vector2(0.5f, 0.5f);
        titleRect.anchorMax = new Vector2(0.5f, 0.5f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, -10f);
        titleRect.sizeDelta = new Vector2(900f, 70f);

        overlayBody = MakeText(overlay.transform, "OverlayBody",
            new Vector2(0f, -120f), TextAnchor.MiddleCenter, "");
        overlayBody.fontSize = 22;
        RectTransform bodyRect = overlayBody.GetComponent<RectTransform>();
        bodyRect.anchorMin = new Vector2(0.5f, 0.5f);
        bodyRect.anchorMax = new Vector2(0.5f, 0.5f);
        bodyRect.pivot = new Vector2(0.5f, 0.5f);
        bodyRect.anchoredPosition = new Vector2(0f, -110f);
        bodyRect.sizeDelta = new Vector2(900f, 160f);
        overlay.SetActive(false);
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
        if (stageText != null)
            stageText.text = "STAGE " + gm.stageNumber + " " + gm.StageName;
        if (hpFill != null)
            hpFill.fillAmount = gm.maxHp > 0 ? (float)gm.hp / gm.maxHp : 0f;
        if (heartsText != null)
        {
            string sub = gm.subweapon == SubweaponKind.Axe ? "斧"
                : gm.subweapon == SubweaponKind.HolyWater ? "聖水"
                : gm.subweapon == SubweaponKind.Cross ? "十字架" : "なし";
            heartsText.text = "HEART " + gm.hearts + "  サブウェポン: " + sub
                + "   残機 " + gm.lives;
        }
        if (centerText != null) centerText.text = gm.centerMessage;
        if (messageText != null) messageText.text = "";
        RefreshBossBar();
        RefreshOverlay(gm);
    }

    // ボスがいる間だけHPバーを出す
    private void RefreshBossBar()
    {
        if (bossBarRoot == null) return;
        BossEnemy boss = BossEnemy.Instance;
        bool show = boss != null && boss.IsAggro;
        bossBarRoot.SetActive(show);
        if (show && bossFill != null)
            bossFill.fillAmount = boss.MaxHp > 0
                ? (float)boss.Hp / boss.MaxHp : 0f;
    }

    // 状態に応じたオーバーレイ表示
    private void RefreshOverlay(GameManager gm)
    {
        if (overlay == null) return;
        bool show = gm.state != GameManager.GameState.Playing;
        overlay.SetActive(show);
        if (!show) { lastOverlayKey = ""; return; }
        string key = gm.state + ":" + gm.score + ":" + gm.UnlockedStage
            + ":" + gm.difficulty + ":" + gm.loop + ":" + gm.showAchievements;
        if (key == lastOverlayKey) return;
        lastOverlayKey = key;
        bool isTitle = gm.state == GameManager.GameState.Title;
        if (overlayLogo != null) overlayLogo.enabled = isTitle;
        switch (gm.state)
        {
            case GameManager.GameState.Title:
                // ロゴが無い場合のフォールバック
                overlayTitle.text = overlayLogo != null && overlayLogo.sprite != null
                    ? "" : "月下の城";
                overlayBody.text = gm.showAchievements
                    ? Achievements.ListText() + "\nAキーで戻る"
                    : "ENTER / クリック でスタート\n"
                    + "解放済みステージ: 1〜" + gm.UnlockedStage
                    + "（数字キーで選択）   ハイスコア: " + gm.HighScore + "\n"
                    + "難易度: " + gm.DifficultyName + "（Dキー）   "
                    + gm.loop + "周目（Lキー）   "
                    + "実績 " + Achievements.UnlockedCount + "/"
                    + Achievements.All.Length + "（Aキー）\n"
                    + "←→移動  Spaceジャンプ  X鞭  Cサブウェポン  Rリスタート";
                break;
            case GameManager.GameState.StageClear:
                overlayTitle.text = "STAGE CLEAR!";
                overlayBody.text = "スコア " + gm.score
                    + (gm.stageNumber >= GameManager.MaxStage
                        ? "\n城に朝が来る…" : "\n次のステージへ進みます…");
                break;
            case GameManager.GameState.GameOver:
                overlayTitle.text = "GAME OVER";
                overlayBody.text = "スコア " + gm.score
                    + "   ハイスコア " + gm.HighScore
                    + "\nENTER: このステージを再挑戦   ESC: タイトルへ";
                break;
            case GameManager.GameState.Ending:
                overlayTitle.text = "THE END";
                overlayBody.text = "月下の城に朝が来た。\n"
                    + "最終スコア " + gm.score
                    + "   ハイスコア " + gm.HighScore
                    + "\n" + (gm.loop + 1) + "周目が解放された！"
                    + "（タイトルでLキー）"
                    + "\nENTER: タイトルへ";
                break;
        }
    }
}
