using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// ゲーム全体の進行管理：シングルトンでHP・スコア・残機・タイマーを保持する
// UIへの反映はHUDManager経由で行い、未設定でも落ちないようnullチェックする
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [SerializeField] private GameObject heartPrefab; // ハート（回復アイテム）のプレハブ
    [SerializeField] private HUDManager hud;         // UI管理（未設定可）

    public int maxHp = 16;      // プレイヤーの最大HP
    public int hp;              // 現在HP
    public int score;           // スコア
    public int lives = 3;       // 残機
    public float timeLeft = 300f; // 制限時間（秒）
    public int stageNumber = 1; // ステージ番号

    public bool IsStageCleared { get; private set; }
    public bool IsGameOver { get; private set; }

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
        hp = maxHp;
        if (hud == null) hud = FindObjectOfType<HUDManager>();
    }

    private void Update()
    {
        // Rキーでステージ最初からやり直す
        if (Input.GetKeyDown(KeyCode.R)) Restart();
        // 制限時間を減らす。0になったらゲームオーバー
        if (IsStageCleared || IsGameOver) return;
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            timeLeft = 0f;
            GameOver();
        }
        // v2: シーン再読み込みでHUDが作り直されるため、参照が切れていたら探し直す
        // （GameManagerはDontDestroyOnLoadで残るがHUD Canvasはシーン所属のため）
        if (hud == null) hud = FindObjectOfType<HUDManager>();
        if (hud != null) hud.Refresh();
    }

    // スコア加算
    public void AddScore(int value)
    {
        score += value;
        if (hud != null) hud.Refresh();
    }

    // プレイヤーへのダメージ。HPが尽きたら残機を減らす
    public void DamagePlayer(int damage)
    {
        if (IsStageCleared || IsGameOver) return;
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
            roll < 0.40f ? Pickup.Kind.Heart :
            roll < 0.60f ? Pickup.Kind.Coin :
            roll < 0.72f ? Pickup.Kind.GemBlue :
            roll < 0.82f ? Pickup.Kind.Meat :
            roll < 0.90f ? Pickup.Kind.GemRed :
            roll < 0.96f ? Pickup.Kind.MoneyBag :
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

    // ステージクリア：残り時間をボーナスに加算する
    // v2: 従来はクリア表示だけで止まっていたため、2.5秒後に次のステージへ進む
    public void StageClear()
    {
        if (IsStageCleared) return;
        IsStageCleared = true;
        AddScore(Mathf.FloorToInt(timeLeft) * 10);
        if (hud != null) hud.Refresh();
        StartCoroutine(AdvanceAfterClear());
    }

    private IEnumerator AdvanceAfterClear()
    {
        yield return new WaitForSeconds(2.5f);
        if (stageNumber < 3)
        {
            stageNumber++;
            Restart();
        }
        // ステージ3をクリアした場合はそのまま（STAGE CLEAR表示で終了）
    }

    // ゲームオーバー
    public void GameOver()
    {
        if (IsGameOver) return;
        IsGameOver = true;
        if (hud != null) hud.Refresh();
    }

    // ステージを最初からやり直す（HP・タイマーを初期化して再読み込み）
    public void Restart()
    {
        hp = maxHp;
        timeLeft = 300f;
        IsStageCleared = false;
        IsGameOver = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
