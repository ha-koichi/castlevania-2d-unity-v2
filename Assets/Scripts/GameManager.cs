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

    // ハートをドロップする（プレハブ未設定なら何もしない）
    public void SpawnHeart(Vector3 position)
    {
        if (heartPrefab == null) return;
        Instantiate(heartPrefab, position, Quaternion.identity);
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
