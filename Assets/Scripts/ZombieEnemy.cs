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
        if (rb == null) return;
        if (!PlayerInRange(10f))
        {
            rb.velocity = new Vector2(0f, rb.velocity.y);
            return;
        }
        float dir = player.position.x >= transform.position.x ? 1f : -1f;
        // 崖の手前では止まる（穴に落ち続けない）
        int dirInt = dir > 0f ? 1 : -1;
        if (IsCliffAhead(dirInt) && !IsWallAhead(dirInt))
            rb.velocity = new Vector2(0f, rb.velocity.y);
        else
            rb.velocity = new Vector2(dir * speed, rb.velocity.y);
        if (sr != null) sr.flipX = dir < 0f;
    }
    private void Update() { CheckFall(); }
}
