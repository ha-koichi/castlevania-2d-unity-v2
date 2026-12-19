using UnityEngine;

// 蜘蛛：天井から糸でぶら下がり、プレイヤーが真下に来たら降りてくる
public class FleamanEnemy : Enemy
{
    [SerializeField] private float hopInterval = 0.9f; // 跳躍間隔
    [SerializeField] private float hopSpeedX = 2.6f;
    [SerializeField] private float hopSpeedY = 6.5f;
    [SerializeField] private float activeRange = 9f;   // 近づくと動き出す

    private float hopTimer;

    protected override void Awake()
    {
        base.Awake();
        maxHp = 1;
        scoreValue = 100;
        contactDamage = 1;
        hp = maxHp;
    }

    private void Update()
    {
        CheckFall();
        if (player == null || rb == null) return;
        if (Vector2.Distance(transform.position, player.position) > activeRange) return;
        hopTimer += Time.deltaTime;
        // 頂点での二段跳び防止：落下/静止かつ地面が近いときだけ
        bool grounded = rb.velocity.y <= 0.1f && IsCliffAhead(0) == false;
        if (grounded && hopTimer >= hopInterval)
        {
            hopTimer = 0f;
            float dir = player.position.x >= transform.position.x ? 1f : -1f;
            // 跳ぶ高さに少しランダム性
            rb.velocity = new Vector2(dir * hopSpeedX,
                hopSpeedY * Random.Range(0.8f, 1.15f));
            SpriteRenderer sr = GetComponent<SpriteRenderer>();
            if (sr != null) sr.flipX = dir < 0f;
        }
    }
}
