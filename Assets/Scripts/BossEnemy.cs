using UnityEngine;

// ボス「月下の城主」：ジャンプ攻撃。HP半分で第2形態（高速化・火球・コウモリ召喚）
public class BossEnemy : Enemy
{
    public static BossEnemy Instance { get; private set; }
    public bool IsAggro { get; private set; } // プレイヤーが近づいたら戦闘開始
    private Vector3 homePosition;
    private int summonedAlive;
    [SerializeField] private float jumpSpeedX = 4f; // 横方向のジャンプ速度
    [SerializeField] private float jumpSpeedY = 8f; // 縦方向のジャンプ速度
    [SerializeField] private float jumpInterval = 3f; // ジャンプ間隔（秒）

    private float jumpTimer; // 次のジャンプまでの残り時間
    private SpriteAnimator animator; // 待機アニメーション
    private bool wasGrounded = true;
    private bool phase2;          // 第2形態かどうか
    private float fireballTimer;  // 火球の間隔
    private float summonTimer;    // コウモリ召喚の間隔

    protected override void Awake()
    {
        base.Awake();
        // 最終ステージのボスは強化版
        maxHp = GameManager.Instance != null && GameManager.Instance.stageNumber >= 5 ? 32 : 20;
        scoreValue = 1000;  // 倒した時のスコア
        contactDamage = 2;  // 接触ダメージ2
        hp = maxHp;
        Instance = this;
        homePosition = transform.position;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    protected override void Start()
    {
        base.Start(); // player参照の取得
        animator = GetComponent<SpriteAnimator>();
    }

    private void Update()
    {
        // 穴に落ちたら定位置へ戻る（ボス戦が消えない）
        if (transform.position.y < -6f)
        {
            transform.position = homePosition;
            if (rb != null) rb.velocity = Vector2.zero;
        }
        // プレイヤーが近づくまでは待機（全域アグロ防止）
        if (!IsAggro)
        {
            if (PlayerInRange(11f))
            {
                IsAggro = true;
                SoundManager.Play("boss_roar");
                if (GameManager.Instance != null)
                    GameManager.Instance.ShowMessage("月下の城主が現れた！");
            }
            else return;
        }
        // 空中ではジャンプ姿勢、着地で待機アニメーションに戻す
        bool grounded = rb != null && Mathf.Abs(rb.velocity.y) < 0.1f;
        if (animator != null && grounded != wasGrounded)
        {
            if (grounded) animator.Play(AssetFactory.Frames("boss_idle", 2), 2f);
            else animator.Show(AssetFactory.Get("boss_jump"));
        }
        wasGrounded = grounded;

        // HP半分で第2形態へ移行
        if (!phase2 && hp <= maxHp / 2)
            EnterPhase2();
        if (phase2 && player != null)
        {
            fireballTimer += Time.deltaTime;
            if (fireballTimer >= 2.2f)
            {
                fireballTimer = 0f;
                Vector2 dir = ((Vector2)player.position
                    - (Vector2)transform.position).normalized;
                EnemyProjectile.ShootFireball(
                    transform.position + Vector3.up * 0.5f, dir * 5.5f);
            }
            summonTimer += Time.deltaTime;
            if (summonTimer >= 7f)
            {
                summonTimer = 0f;
                SummonBat();
            }
        }
        jumpTimer += Time.deltaTime;
        if (jumpTimer < jumpInterval) return;
        jumpTimer = 0f;
        if (player == null || rb == null) return;
        // プレイヤー方向へジャンプする
        float dir = player.position.x >= transform.position.x ? 1f : -1f;
        rb.velocity = new Vector2(dir * jumpSpeedX, jumpSpeedY);
        if (sr != null) sr.flipX = dir < 0f;
    }

    // 第2形態：咆哮と爆発、高速化、赤く染まる
    private void EnterPhase2()
    {
        phase2 = true;
        jumpInterval = 1.7f;
        jumpSpeedX = 5.2f;
        contactDamage = 3;
        SoundManager.Play("boss_roar");
        EffectPlayer.Play("explosion", 4, transform.position, 0.6f, 2.2f);
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(1f, 0.55f, 0.55f, 1f);
        if (GameManager.Instance != null)
            GameManager.Instance.ShowMessage("月下の城主が本気を出した！");
    }

    // コウモリを1体召喚する
    private void SummonBat()
    {
        // 召喚コウモリは同時に3体まで
        if (FindObjectsOfType<BatEnemy>().Length >= 3) return;
        Vector3 pos = transform.position + new Vector3(
            Random.Range(-3f, 3f), 2.5f, 0f);
        GameObject go = new GameObject("Bat");
        go.transform.position = pos;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        Sprite[] frames = AssetFactory.Frames("bat_flap", 4);
        sr.sprite = frames[0];
        sr.sortingOrder = 1;
        Rigidbody2D batRb = go.AddComponent<Rigidbody2D>();
        batRb.gravityScale = 0f;
        batRb.freezeRotation = true;
        go.AddComponent<BoxCollider2D>();
        go.AddComponent<BatEnemy>();
        SpriteAnimator animator = go.AddComponent<SpriteAnimator>();
        animator.Play(frames, 10f);
        EffectPlayer.Play("soul", 3, pos, 0.5f, 0.9f, 0.4f);
    }
}
