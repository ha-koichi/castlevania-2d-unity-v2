using UnityEngine;

// ボス：3秒ごとにプレイヤー方向へ大きくジャンプする
public class BossEnemy : Enemy
{
    [SerializeField] private float jumpSpeedX = 4f; // 横方向のジャンプ速度
    [SerializeField] private float jumpSpeedY = 8f; // 縦方向のジャンプ速度
    [SerializeField] private float jumpInterval = 3f; // ジャンプ間隔（秒）

    private float jumpTimer; // 次のジャンプまでの残り時間

    protected override void Awake()
    {
        base.Awake();
        maxHp = 20;         // HP20
        scoreValue = 1000;  // 倒した時のスコア
        contactDamage = 2;  // 接触ダメージ2
        hp = maxHp;
    }

    // Startは基底に任せる（player参照をタグで探す）
    private void Update()
    {
        jumpTimer += Time.deltaTime;
        if (jumpTimer < jumpInterval) return;
        jumpTimer = 0f;
        if (player == null || rb == null) return;
        // プレイヤー方向へジャンプする
        float dir = player.position.x >= transform.position.x ? 1f : -1f;
        rb.velocity = new Vector2(dir * jumpSpeedX, jumpSpeedY);
    }
}
