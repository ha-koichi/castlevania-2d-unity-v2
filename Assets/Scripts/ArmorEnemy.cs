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
        maxHp = 6;
        scoreValue = 400;
        contactDamage = 3;
        hp = maxHp;
    }

    private void FixedUpdate()
    {
        if (rb == null) return;
        if (IsWallAhead(direction) || IsCliffAhead(direction))
            direction *= -1;
        rb.velocity = new Vector2(direction * speed, rb.velocity.y);
        if (sr != null) sr.flipX = direction < 0;
    }
    private void Update() { CheckFall(); }
}
