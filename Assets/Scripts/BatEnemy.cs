using UnityEngine;

// コウモリの敵：サイン波で飛びながらプレイヤーへゆっくり接近する
public class BatEnemy : Enemy
{
    [SerializeField] private float approachSpeed = 0.8f; // プレイヤーへの接近速度
    [SerializeField] private float amplitude = 0.5f;     // サイン波の振幅
    [SerializeField] private float frequency = 2f;       // サイン波の速さ

    private float elapsed; // 経過時間（サイン波用）

    protected override void Awake()
    {
        base.Awake();
        maxHp = 1;          // HP1
        scoreValue = 50;
        contactDamage = 1;  // 接触ダメージ1
        hp = maxHp;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (player == null || rb == null) return;

        // プレイヤー方向へゆっくり接近
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        // サイン波で上下に揺らす
        float sineY = Mathf.Sin(elapsed * frequency * Mathf.PI) * amplitude;
        rb.velocity = toPlayer * approachSpeed + Vector2.up * sineY;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = toPlayer.x < 0f;
    }
}
