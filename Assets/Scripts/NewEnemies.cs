using UnityEngine;

// 蜘蛛：天井から糸でぶら下がり、プレイヤーが真下に来たら降りてくる
public class SpiderEnemy : Enemy
{
    [SerializeField] private float dropSpeed = 3.2f;  // 降下速度
    [SerializeField] private float riseSpeed = 1.4f;  // 上昇速度
    [SerializeField] private float dropRange = 1.6f;  // 反応する横距離
    [SerializeField] private float dropDepth = 3.2f;  // 降りる深さ

    private float homeY;
    private bool dropping;
    private LineRenderer thread;

    protected override void Awake()
    {
        base.Awake();
        maxHp = 2;
        scoreValue = 150;
        contactDamage = 1;
        hp = maxHp;
        homeY = transform.position.y;
        if (rb != null) rb.gravityScale = 0f;
        // 糸を線で描く
        thread = gameObject.AddComponent<LineRenderer>();
        thread.positionCount = 2;
        thread.startWidth = 0.03f;
        thread.endWidth = 0.03f;
        thread.material = new Material(Shader.Find("Sprites/Default"));
        thread.startColor = new Color(0.8f, 0.8f, 0.9f, 0.7f);
        thread.endColor = new Color(0.8f, 0.8f, 0.9f, 0.7f);
        thread.sortingOrder = -3;
    }

    private void Update()
    {
        if (rb == null) return;
        float targetY = homeY;
        if (player != null
            && Mathf.Abs(player.position.x - transform.position.x) < dropRange
            && player.position.y < transform.position.y)
            dropping = true;
        if (dropping)
        {
            targetY = homeY - dropDepth;
            if (transform.position.y <= targetY + 0.05f) dropping = false;
        }
        float speed = dropping ? dropSpeed : riseSpeed;
        float newY = Mathf.MoveTowards(transform.position.y, targetY, speed * Time.deltaTime);
        rb.velocity = new Vector2(0f, (newY - transform.position.y) / Mathf.Max(Time.deltaTime, 0.001f));
        if (thread != null)
        {
            thread.SetPosition(0, new Vector3(transform.position.x, homeY + 2f, 0f));
            thread.SetPosition(1, transform.position + Vector3.up * 0.3f);
        }
    }
}

// 小鬼（フリーマン）：プレイヤーに向かってぴょんぴょん跳ねる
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
        if (player == null || rb == null) return;
        if (Vector2.Distance(transform.position, player.position) > activeRange) return;
        hopTimer += Time.deltaTime;
        bool grounded = Mathf.Abs(rb.velocity.y) < 0.1f;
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
