using UnityEngine;

// 幽霊：壁をすり抜ける想定で、ゆっくりプレイヤーへ漂い寄る
public class GhostEnemy : Enemy
{
    [SerializeField] private float speed = 0.7f;    // 接近速度
    [SerializeField] private float sway = 0.6f;     // 横揺れの大きさ

    private float elapsed;

    protected override void Awake()
    {
        base.Awake();
        maxHp = 2;
        scoreValue = 150;
        contactDamage = 1;
        hp = maxHp;
        if (rb != null) rb.gravityScale = 0f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (player == null || rb == null) return;
        Vector2 toPlayer = ((Vector2)player.position - (Vector2)transform.position).normalized;
        Vector2 side = new Vector2(-toPlayer.y, toPlayer.x)
            * Mathf.Sin(elapsed * 2.2f) * sway;
        rb.velocity = toPlayer * speed + side;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = toPlayer.x < 0f;
    }
}
