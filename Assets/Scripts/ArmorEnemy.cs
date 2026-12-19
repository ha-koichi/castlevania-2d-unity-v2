using UnityEngine;

// 鎧騎士：硬くて重い。ゆっくり歩き回り、接触ダメージが大きい
public class ArmorEnemy : Enemy
{
    [SerializeField] private float speed = 0.8f;      // 移動速度
    [SerializeField] private LayerMask groundLayer = 1; // 地面レイヤー（Default）

    private int direction = -1; // 移動方向（最初は左＝プレイヤー側へ）

    protected override void Awake()
    {
        base.Awake();
        maxHp = 8;
        scoreValue = 400;
        contactDamage = 3;
        hp = maxHp;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        // 壁・崖チェック（SkeletonEnemyと同じ方式）
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.2f;
        RaycastHit2D wallHit = Physics2D.Raycast(
            origin, Vector2.right * direction, 0.5f, groundLayer);
        Vector2 cliffOrigin = (Vector2)transform.position
            + Vector2.right * direction * 0.5f + Vector2.down * 0.2f;
        RaycastHit2D cliffHit = Physics2D.Raycast(cliffOrigin, Vector2.down, 1f, groundLayer);
        if (wallHit.collider != null || cliffHit.collider == null)
            direction *= -1;
        rb.velocity = new Vector2(direction * speed, rb.velocity.y);
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = direction < 0f;
    }
}
