using UnityEngine;

// ボス：3秒ごとにプレイヤー方向へ大きくジャンプする
public class BossEnemy : Enemy
{
    [SerializeField] private float jumpSpeedX = 4f; // 横方向のジャンプ速度
    [SerializeField] private float jumpSpeedY = 8f; // 縦方向のジャンプ速度
    [SerializeField] private float jumpInterval = 3f; // ジャンプ間隔（秒）

    private float jumpTimer; // 次のジャンプまでの残り時間
    private SpriteAnimator animator; // 待機アニメーション
    private bool wasGrounded = true;

    protected override void Awake()
    {
        base.Awake();
        maxHp = 20;         // HP20
        scoreValue = 1000;  // 倒した時のスコア
        contactDamage = 2;  // 接触ダメージ2
        hp = maxHp;
    }

    protected override void Start()
    {
        base.Start(); // player参照の取得
        animator = GetComponent<SpriteAnimator>();
    }

    private void Update()
    {
        // 空中ではジャンプ姿勢、着地で待機アニメーションに戻す
        bool grounded = rb != null && Mathf.Abs(rb.velocity.y) < 0.1f;
        if (animator != null && grounded != wasGrounded)
        {
            if (grounded) animator.Play(AssetFactory.Frames("boss_idle", 2), 2f);
            else animator.Show(AssetFactory.Get("boss_jump"));
        }
        wasGrounded = grounded;
        jumpTimer += Time.deltaTime;
        if (jumpTimer < jumpInterval) return;
        jumpTimer = 0f;
        if (player == null || rb == null) return;
        // プレイヤー方向へジャンプする
        float dir = player.position.x >= transform.position.x ? 1f : -1f;
        rb.velocity = new Vector2(dir * jumpSpeedX, jumpSpeedY);
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = dir < 0f;
    }
}
