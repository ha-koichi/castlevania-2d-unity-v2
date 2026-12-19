using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// ゲーム全体の進行管理：シングルトンでHP・スコア・残機・タイマーを保持する
// 大拡張パックで状態管理（タイトル／プレイ／クリア／ゲームオーバー／エンディング）、
// サブウェポンとハート弾薬、ステージ解放とハイスコア保存を追加した。
// UIへの反映はHUDManager経由で行い、未設定でも落ちないようnullチェックする
public class GameManager : MonoBehaviour
{
    public enum GameState { Title, Playing, StageClear, GameOver, Ending }

    public static GameManager Instance { get; private set; }
    private static bool titleShown; // シーン再読み込みでタイトルに戻らないための記録

    [SerializeField] private GameObject heartPrefab; // ハート（回復アイテム）のプレハブ
    [SerializeField] private HUDManager hud;         // UI管理（未設定可）

    public int maxHp = 16;      // プレイヤーの最大HP
    public int hp;              // 現在HP
    public int score;           // スコア
    public int lives = 3;       // 残機
    public float timeLeft = 300f; // 制限時間（秒）
    public int stageNumber = 1; // ステージ番号（1〜5）
    public int hearts = 5;      // サブウェポンの弾薬
    public SubweaponKind subweapon = SubweaponKind.None; // 装備中サブウェポン
    public GameState state = GameState.Title;
    public string centerMessage = ""; // 画面中央の一時メッセージ

    public const int MaxStage = 5;
    private float messageTimer;
    private int scoreAtStageStart; // Rリスタート等でのスコア稼ぎ防止
    private int cachedUnlocked = -1;
    private int cachedHighScore = -1;

    // 難易度（0=EASY, 1=NORMAL, 2=HARD）と周回
    public int difficulty = 1;
    public int loop = 1;              // 現在の周回（1始まり）
    public bool showAchievements;     // タイトルで実績一覧を表示中
    public bool damageTakenThisStage; // 無傷クリア判定用

    public string DifficultyName
    {
        get { return difficulty == 0 ? "EASY" : difficulty == 2 ? "HARD" : "NORMAL"; }
    }

    // 解放済みの最大周回（クリアするたびに増える）
    public int MaxLoop
    {
        get { return Mathf.Max(1, PlayerPrefs.GetInt("maxLoop", 1)); }
    }

    // 敵HP倍率：難易度×周回
    public float EnemyHpMultiplier
    {
        get
        {
            float diff = difficulty == 0 ? 0.7f : difficulty == 2 ? 1.5f : 1f;
            return diff * (1f + 0.25f * (loop - 1));
        }
    }

    // 敵接触ダメージ加算
    public int EnemyDamageBonus
    {
        get
        {
            int diff = difficulty == 0 ? -1 : difficulty == 2 ? 1 : 0;
            return diff + (loop >= 3 ? 1 : 0);
        }
    }

    // スコア倍率
    public float ScoreMultiplier
    {
        get
        {
            float diff = difficulty == 0 ? 0.8f : difficulty == 2 ? 1.5f : 1f;
            return diff * (1f + 0.2f * (loop - 1));
        }
    }

    public bool IsPlaying { get { return state == GameState.Playing; } }
    public bool IsStageCleared { get { return state == GameState.StageClear; } }
    public bool IsGameOver { get { return state == GameState.GameOver; } }

    // ステージ名（HUD表示用）
    public string StageName
    {
        get
        {
            switch (stageNumber)
            {
                case 1: return "城門前";
                case 2: return "大広間";
                case 3: return "玉座の間";
                case 4: return "地下墓地";
                case 5: return "時計塔・玉座";
                default: return "";
            }
        }
    }

    // 解放済みステージ（PlayerPrefsに保存）
    public int UnlockedStage
    {
        get
        {
            if (cachedUnlocked < 0)
                cachedUnlocked = Mathf.Clamp(
                    PlayerPrefs.GetInt("unlockedStage", 1), 1, MaxStage);
            return cachedUnlocked;
        }
    }

    public int HighScore
    {
        get
        {
            if (cachedHighScore < 0)
                cachedHighScore = PlayerPrefs.GetInt("highScore", 0);
            return cachedHighScore;
        }
    }

    private void SaveHighScore()
    {
        if (score <= HighScore) return;
        cachedHighScore = score;
        PlayerPrefs.SetInt("highScore", score);
        PlayerPrefs.Save();
    }

    // Build Settings未登録でも動くよう、名前でシーンを読み直す
    private void ReloadScene()
    {
        Scene scene = SceneManager.GetActiveScene();
        if (scene.buildIndex >= 0) SceneManager.LoadScene(scene.buildIndex);
        else SceneManager.LoadScene(scene.name);
    }

    private void Awake()
    {
        // シングルトン化（重複したら後から来た方を消す）
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        difficulty = Mathf.Clamp(PlayerPrefs.GetInt("difficulty", 1), 0, 2);
        loop = Mathf.Clamp(PlayerPrefs.GetInt("loop", 1), 1, MaxLoop);
        hp = maxHp;
        if (hud == null) hud = FindObjectOfType<HUDManager>();
        // 初回はタイトル画面、再読み込み後はそのままプレイ
        state = titleShown ? GameState.Playing : GameState.Title;
        Time.timeScale = state == GameState.Title ? 0f : 1f;
        StartCoroutine(StartBgmDelayed());
    }

    private IEnumerator StartBgmDelayed()
    {
        yield return null; // 初回生成コストをタイトル表示の後へずらす
        SoundManager.PlayBgm(state == GameState.Title ? 0 : stageNumber);
    }

    private void Update()
    {
        if (messageTimer > 0f)
        {
            messageTimer -= Time.unscaledDeltaTime;
            if (messageTimer <= 0f) centerMessage = "";
        }

        switch (state)
        {
            case GameState.Title:
                if (Input.GetKeyDown(KeyCode.D))
                {
                    difficulty = (difficulty + 1) % 3;
                    PlayerPrefs.SetInt("difficulty", difficulty);
                    PlayerPrefs.Save();
                    SoundManager.Play("select");
                    if (hud != null) hud.Refresh();
                }
                if (Input.GetKeyDown(KeyCode.L))
                {
                    loop = loop >= MaxLoop ? 1 : loop + 1;
                    PlayerPrefs.SetInt("loop", loop);
                    PlayerPrefs.Save();
                    SoundManager.Play("select");
                    if (hud != null) hud.Refresh();
                }
                if (Input.GetKeyDown(KeyCode.A))
                {
                    showAchievements = !showAchievements;
                    SoundManager.Play("select");
                    if (hud != null) hud.Refresh();
                }
                // Enter／クリックでステージ1、数字キーで解放済みステージから開始
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Space)
                    || Input.GetMouseButtonDown(0))
                    StartGame(1);
                for (int i = 1; i <= MaxStage; i++)
                {
                    if (Input.GetKeyDown(KeyCode.Alpha0 + i) && i <= UnlockedStage)
                        StartGame(i);
                }
                break;
            case GameState.Playing:
                if (Input.GetKeyDown(KeyCode.R)) Restart();
                timeLeft -= Time.deltaTime;
                if (timeLeft <= 0f)
                {
                    timeLeft = 0f;
                    GameOver();
                }
                break;
            case GameState.GameOver:
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.R))
                    RetryStage();
                if (Input.GetKeyDown(KeyCode.Escape)) BackToTitle();
                break;
            case GameState.Ending:
                if (Input.GetKeyDown(KeyCode.Return) || Input.GetMouseButtonDown(0))
                    BackToTitle();
                break;
        }

        // シーン再読み込みでHUDが作り直されるため、参照が切れていたら探し直す
        if (hud == null) hud = FindObjectOfType<HUDManager>();
        if (hud != null) hud.Refresh();
    }

    // タイトルからゲーム開始（状態を初期化してシーンを読み直す）
    public void StartGame(int stage)
    {
        titleShown = true;
        stageNumber = Mathf.Clamp(stage, 1, MaxStage);
        LevelBuilder.CheckpointStage = -1;
        score = 0;
        scoreAtStageStart = 0;
        lives = 3;
        hp = maxHp;
        hearts = 5 + (loop - 1) * 3; // 周回ボーナス
        damageTakenThisStage = false;
        subweapon = SubweaponKind.None;
        timeLeft = 300f;
        state = GameState.Playing;
        Time.timeScale = 1f;
        SoundManager.Play("select");
        SoundManager.PlayBgm(stageNumber);
        ReloadScene();
    }

    // ゲームオーバーから同じステージを再挑戦
    private void RetryStage()
    {
        score = scoreAtStageStart;
        lives = 3;
        hp = maxHp;
        hearts = Mathf.Max(hearts, 5);
        timeLeft = 300f;
        state = GameState.Playing;
        Time.timeScale = 1f;
        SoundManager.PlayBgm(stageNumber);
        ReloadScene();
    }

    // タイトル画面へ戻る
    private void BackToTitle()
    {
        titleShown = false;
        stageNumber = 1;
        state = GameState.Title;
        Time.timeScale = 0f;
        SoundManager.PlayBgm(0);
        ReloadScene();
    }

    // 画面中央に一時メッセージを表示する
    public void ShowMessage(string message, float seconds = 2f)
    {
        centerMessage = message;
        messageTimer = seconds;
    }

    // スコア加算
    public void AddScore(int value)
    {
        score += Mathf.RoundToInt(value * ScoreMultiplier);
        if (score >= 10000) Achievements.Unlock("score_10000");
        if (hud != null) hud.Refresh();
    }

    // ハート弾薬の増減
    public void AddHearts(int value)
    {
        hearts = Mathf.Clamp(hearts + value, 0, 99);
    }

    // サブウェポンを装備する
    public void EquipSubweapon(SubweaponKind kind)
    {
        subweapon = kind;
        string name = kind == SubweaponKind.Axe ? "斧"
            : kind == SubweaponKind.HolyWater ? "聖水"
            : kind == SubweaponKind.Cross ? "十字架" : "";
        if (name != "") ShowMessage("サブウェポン「" + name + "」を手に入れた！ Cキーで使用");
    }

    // プレイヤーへのダメージ。HPが尽きたら残機を減らす
    public void DamagePlayer(int damage)
    {
        if (!IsPlaying) return;
        hp -= damage;
        if (hp <= 0)
        {
            hp = 0;
            lives--;
            if (lives <= 0)
            {
                GameOver();
            }
            else
            {
                // 残機があれば同じステージから再開
                Restart();
            }
        }
        if (hud != null) hud.Refresh();
    }

    // ハートをドロップする（プレハブがあればそれ、なければアセットパックから生成）
    public void SpawnHeart(Vector3 position)
    {
        if (heartPrefab != null)
        {
            Instantiate(heartPrefab, position, Quaternion.identity);
            return;
        }
        SpawnItem(Pickup.Kind.Heart, position);
    }

    // ランダムなアイテムをドロップする（敵・キャンドル用）
    public void SpawnRandomItem(Vector3 position)
    {
        float roll = Random.value;
        Pickup.Kind kind =
            roll < 0.34f ? Pickup.Kind.Heart :
            roll < 0.52f ? Pickup.Kind.Coin :
            roll < 0.62f ? Pickup.Kind.GemBlue :
            roll < 0.72f ? Pickup.Kind.Meat :
            roll < 0.80f ? Pickup.Kind.Axe :
            roll < 0.88f ? Pickup.Kind.HolyWater :
            roll < 0.93f ? Pickup.Kind.GemRed :
            roll < 0.97f ? Pickup.Kind.MoneyBag :
            roll < 0.99f ? Pickup.Kind.Cross :
                           Pickup.Kind.Potion;
        SpawnItem(kind, position);
    }

    // アセットパックのスプライトでアイテムを生成する
    public void SpawnItem(Pickup.Kind kind, Vector3 position)
    {
        Sprite sprite = AssetFactory.Get(Pickup.SpriteNameFor(kind));
        if (sprite == null) return;
        GameObject go = new GameObject("Pickup_" + kind);
        go.transform.position = position;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 1;
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        Pickup pickup = go.AddComponent<Pickup>();
        pickup.kind = kind;
    }

    // ステージクリア：残り時間をボーナスに加算し、次ステージを解放する
    public void StageClear()
    {
        if (!IsPlaying) return;
        state = GameState.StageClear;
        Time.timeScale = 0f; // クリア表示中は世界を止める
        AddScore(Mathf.FloorToInt(timeLeft) * 2);
        SaveHighScore();
        if (stageNumber < MaxStage)
        {
            int unlocked = Mathf.Max(UnlockedStage, stageNumber + 1);
            cachedUnlocked = unlocked;
            PlayerPrefs.SetInt("unlockedStage", unlocked);
            PlayerPrefs.Save();
        }
        if (stageNumber == 1) Achievements.Unlock("first_clear");
        if (!damageTakenThisStage) Achievements.Unlock("no_damage");
        SoundManager.StopBgm();
        SoundManager.PlayJingle(stageNumber >= MaxStage ? "ending" : "clear");
        if (hud != null) hud.Refresh();
        StartCoroutine(AdvanceAfterClear());
    }

    private IEnumerator AdvanceAfterClear()
    {
        yield return new WaitForSecondsRealtime(3f);
        if (stageNumber < MaxStage)
        {
            stageNumber++;
            LevelBuilder.CheckpointStage = -1;
            scoreAtStageStart = score;
            damageTakenThisStage = false;
            Restart();
        }
        else
        {
            // 最終ステージクリア：エンディング
            state = GameState.Ending;
            SaveHighScore();
            Achievements.Unlock("all_clear");
            if (difficulty == 2) Achievements.Unlock("hard_clear");
            if (loop >= 2) Achievements.Unlock("loop2_clear");
            // 次の周回を解放する
            if (MaxLoop < loop + 1)
            {
                PlayerPrefs.SetInt("maxLoop", loop + 1);
                PlayerPrefs.Save();
            }
            if (hud != null) hud.Refresh();
        }
    }

    // ゲームオーバー
    public void GameOver()
    {
        if (state == GameState.GameOver || state == GameState.Ending) return;
        state = GameState.GameOver;
        Time.timeScale = 0f;
        SaveHighScore();
        SoundManager.StopBgm();
        SoundManager.PlayJingle("gameover");
        if (hud != null) hud.Refresh();
    }

    // ステージを最初からやり直す（HP・タイマーを初期化して再読み込み）
    public void Restart()
    {
        score = scoreAtStageStart;
        hp = maxHp;
        timeLeft = 300f;
        state = GameState.Playing;
        Time.timeScale = 1f;
        SoundManager.PlayBgm(stageNumber);
        ReloadScene();
    }
}
