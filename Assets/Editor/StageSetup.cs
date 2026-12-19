// StageSetup.cs
// メニューからステージの土台を自動生成するエディタスクリプト。
// 使い方: Unityエディタのメニュー [Tools] > [Castlevania-like] > [Setup Stage 1] を選ぶ。
// 注意: GameManager / LevelBuilder / HUDManager / CameraFollow は
//       Assets/Scripts/ 側で用意される前提。未作成の状態でこのスクリプトを
//       コンパイルするとエラーになるので、先にスクリプト類を揃えてから使うこと。
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static class StageSetup
{
    // メニューに表示する項目名
    [MenuItem("Tools/Castlevania-like/Setup Stage 1")]
    public static void SetupStage1()
    {
        // 空のシーンで使う想定。既存オブジェクトがあっても重複だけ避ける。
        EnsureMainCamera();
        EnsureGameManager();
        EnsureLevelBuilder();
        EnsureHUDCanvas();

        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Debug.Log("[StageSetup] Stage 1 の土台を生成しました。Inspector で LevelBuilder のスプライト類を設定してください。");
    }

    // メインカメラ（なければ作成）。CameraFollow を付けてプレイヤーを追従させる。
    static void EnsureMainCamera()
    {
        Camera cam = Camera.main;
        GameObject go;
        if (cam == null)
        {
            go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5f;
            cam.backgroundColor = new Color(0.05f, 0.05f, 0.12f, 1f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = 1000f;
            go.transform.position = new Vector3(0f, 0f, -10f);
        }
        else
        {
            go = cam.gameObject;
            cam.orthographic = true;
            cam.orthographicSize = 5f;
        }

        if (go.GetComponent<CameraFollow>() == null)
        {
            go.AddComponent<CameraFollow>();
        }
    }

    // ゲーム全体の進行管理オブジェクト
    static void EnsureGameManager()
    {
        GameObject go = GameObject.Find("GameManager");
        if (go == null)
        {
            go = new GameObject("GameManager");
        }
        if (go.GetComponent<GameManager>() == null)
        {
            go.AddComponent<GameManager>();
        }
    }

    // 文字列マップからステージを組み立てるオブジェクト
    static void EnsureLevelBuilder()
    {
        GameObject go = GameObject.Find("LevelBuilder");
        if (go == null)
        {
            go = new GameObject("LevelBuilder");
        }
        if (go.GetComponent<LevelBuilder>() == null)
        {
            go.AddComponent<LevelBuilder>();
        }
    }

    // HUD用キャンバス。HPバー・スコア・タイマー・ステージ名の表示枠を作る。
    // HUDManager の各フィールドへの割り当ては Inspector で行うこと。
    static void EnsureHUDCanvas()
    {
        GameObject canvasGo = GameObject.Find("HUD Canvas");
        Canvas canvas;
        if (canvasGo == null)
        {
            canvasGo = new GameObject("HUD Canvas");
            canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>();
            canvasGo.AddComponent<GraphicRaycaster>();
        }
        else
        {
            canvas = canvasGo.GetComponent<Canvas>();
        }

        if (canvasGo.GetComponent<HUDManager>() == null)
        {
            canvasGo.AddComponent<HUDManager>();
        }

        // 子要素を作り、HUDManagerへ割り当てる（自動生成HUDとの二重表示防止）
        EnsureTextChild(canvasGo.transform, "ScoreText", new Vector2(10f, -10f), TextAnchor.UpperLeft, "SCORE 0");
        EnsureTextChild(canvasGo.transform, "TimerText", new Vector2(-10f, -10f), TextAnchor.UpperRight, "TIME 0");
        EnsureTextChild(canvasGo.transform, "StageText", new Vector2(0f, -10f), TextAnchor.UpperCenter, "STAGE 1");
        EnsureTextChild(canvasGo.transform, "MessageText", new Vector2(0f, -80f), TextAnchor.UpperCenter, "");
        EnsureHPBar(canvasGo.transform);
        HUDManager hud = canvasGo.GetComponent<HUDManager>();
        hud.scoreText = canvasGo.transform.Find("ScoreText").GetComponent<Text>();
        hud.timerText = canvasGo.transform.Find("TimerText").GetComponent<Text>();
        hud.stageText = canvasGo.transform.Find("StageText").GetComponent<Text>();
        hud.messageText = canvasGo.transform.Find("MessageText").GetComponent<Text>();
        Transform hpFill = canvasGo.transform.Find("HPBar/HPFill");
        if (hpFill != null) hud.hpFill = hpFill.GetComponent<Image>();
    }

    // HUD用のテキスト1行を作る
    static void EnsureTextChild(Transform parent, string name, Vector2 anchoredPos, TextAnchor alignment, string defaultText)
    {
        if (parent.Find(name) != null)
        {
            return;
        }
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        Text text = go.AddComponent<Text>();
        text.text = defaultText;
        try { text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
        catch (System.ArgumentException)
        {
            try { text.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            catch (System.ArgumentException) { text.font = null; }
        }
        text.fontSize = 20;
        text.color = Color.white;
        text.alignment = alignment;
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0f, 1f);
        rect.anchorMax = new Vector2(1f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(300f, 30f);
    }

    // HPバー（背景＋フィル）の枠を作る
    static void EnsureHPBar(Transform parent)
    {
        if (parent.Find("HPBar") != null)
        {
            return;
        }
        GameObject bg = new GameObject("HPBar");
        bg.transform.SetParent(parent, false);
        Image bgImage = bg.AddComponent<Image>();
        bgImage.color = new Color(0.2f, 0.2f, 0.2f, 0.8f);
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
        fillRect.offsetMin = Vector2.zero;
        fillRect.offsetMax = Vector2.zero;
    }
}
