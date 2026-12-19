using UnityEngine;

// 骸骨の敵：地面を左右に往復する。壁や崖で反転する
public class SkeletonEnemy : Enemy
{
    [SerializeField] private float speed = 1.2f;      // 移動速度
    // v2: 既定値を入れた（0のままだと壁・崖を一切検出せず、毎フレーム反転してその場で震えるため）
    [SerializeField] private LayerMask groundLayer = 1;   // 地面レイヤー（Default）

    private int direction = 1; // 移動方向（1:右、-1:左）
    private float throwTimer = 1.5f; // 骨投げの間隔

    protected override void Awake()
    {
        base.Awake();
        maxHp = 3;
        scoreValue = 100;
        contactDamage = 2; // 接触ダメージ2
        hp = maxHp;
    }

    private void Update()
    {
        // プレイヤーが近ければ骨を投げる
        throwTimer -= Time.deltaTime;
        if (throwTimer > 0f || player == null) return;
        float distance = Vector2.Distance(transform.position, player.position);
        if (distance > 7f) return;
        throwTimer = 2.6f;
        float dir = player.position.x >= transform.position.x ? 1f : -1f;
        EnemyProjectile.ThrowBone(transform.position + Vector3.up * 0.4f,
            new Vector2(dir * 3.6f, 5.2f));
    }

    private void FixedUpdate()
    {
        // 壁チェック：前方に地面（壁）があれば反転
        Vector2 origin = (Vector2)transform.position + Vector2.up * 0.2f;
        RaycastHit2D wallHit = Physics2D.Raycast(
            origin, Vector2.right * direction, 0.5f, groundLayer);

        // 崖チェック：前方下に地面がなければ反転
        Vector2 cliffOrigin = (Vector2)transform.position
            + Vector2.right * direction * 0.5f + Vector2.down * 0.2f;
        RaycastHit2D cliffHit = Physics2D.Raycast(cliffOrigin, Vector2.down, 1f, groundLayer);

        if (wallHit.collider != null || cliffHit.collider == null)
            direction *= -1;

        // 移動と向きの反映
        rb.velocity = new Vector2(direction * speed, rb.velocity.y);
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = direction < 0;
    }
}
