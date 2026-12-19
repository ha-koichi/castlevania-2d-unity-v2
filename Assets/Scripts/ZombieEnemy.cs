using UnityEngine;

// ゾンビ：遅いが丈夫。プレイヤーのいる方向へひたすら歩く
public class ZombieEnemy : Enemy
{
    [SerializeField] private float speed = 0.55f; // 移動速度（スケルトンの半分以下）

    protected override void Awake()
    {
        base.Awake();
        maxHp = 5;
        scoreValue = 200;
        contactDamage = 2;
        hp = maxHp;
    }

    private void FixedUpdate()
    {
        if (player == null || rb == null) return;
        float dir = player.position.x >= transform.position.x ? 1f : -1f;
        rb.velocity = new Vector2(dir * speed, rb.velocity.y);
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = dir < 0f;
    }
}
