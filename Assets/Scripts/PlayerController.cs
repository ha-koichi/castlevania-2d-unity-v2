using UnityEngine;

// プレイヤー操作：移動・ジャンプ・鞭攻撃・被弾を担当する
// 前提：Rigidbody2D + BoxCollider2D、HPはGameManagerが管理する
public class PlayerController : MonoBehaviour
{
    [SerializeField] private float moveSpeed = 5f;      // 移動速度
    [SerializeField] private float jumpForce = 9f;      // ジャンプ力
    [SerializeField] private float whipCooldownTime = 0.35f; // 鞭のクールダウン
    [SerializeField] private int whipDamage = 1;        // 鞭のダメージ
    [SerializeField] private Transform groundCheck;     // 地面判定の中心
    // v2: 既定値を入れた（0のままだと地面・敵を一切検出せず、ジャンプも鞭も効かないため）
    // 地面=Defaultレイヤー(1)、敵=全レイヤー(-1)。プレイヤーは実行時に生成されInspector設定がない
    [SerializeField] private LayerMask groundLayer = 1;
    [SerializeField] private LayerMask enemyLayer = -1;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;
    private float moveInput;          // 左右入力（-1〜1）
    private float whipCooldown;       // 鞭の残りクールダウン
    private float invincibleTimer;    // 無敵の残り時間
    private bool isGrounded;          // 地面にいるか
    private bool isCrouching;         // しゃがみ中か
    private int facing = 1;           // 向き（1:右、-1:左）

    public int Facing => facing;      // 他スクリプトから向きを読む用
    public bool IsInvincible => invincibleTimer > 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        // 地面判定（OverlapCircle）。自分のコライダーは除外する（自分の真下だと常に接地扱いになるため）
        Vector2 checkPos = groundCheck != null
            ? (Vector2)groundCheck.position
            : (Vector2)transform.position + Vector2.down * 0.5f;
        isGrounded = false;
        foreach (Collider2D hit in Physics2D.OverlapCircleAll(checkPos, 0.15f, groundLayer))
        {
            if (hit.gameObject != gameObject) { isGrounded = true; break; }
        }

        // 入力受付（InputManagerの軸定義に依存しないようキー直接判定）
        moveInput = 0f;
        if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) moveInput -= 1f;
        if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) moveInput += 1f;
        // しゃがみは簡易仕様：移動速度が半減するだけ
        isCrouching = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);
        if (moveInput != 0) facing = moveInput > 0 ? 1 : -1;

        // ジャンプ（地面にいる時のみ）
        if (Input.GetKeyDown(KeyCode.Space) && isGrounded && !isCrouching)
        {
            rb.velocity = new Vector2(rb.velocity.x, jumpForce);
        }

        // 鞭攻撃（XキーまたはJキー、クールダウンあり）
        whipCooldown -= Time.deltaTime;
        if ((Input.GetKeyDown(KeyCode.X) || Input.GetKeyDown(KeyCode.J)) && whipCooldown <= 0f)
        {
            WhipAttack();
        }

        // 無敵時間の管理（点滅で表現）
        if (invincibleTimer > 0f)
        {
            invincibleTimer -= Time.deltaTime;
            if (spriteRenderer != null)
                spriteRenderer.enabled = Mathf.FloorToInt(Time.time * 12f) % 2 == 0;
            if (invincibleTimer <= 0f && spriteRenderer != null)
                spriteRenderer.enabled = true;
        }
    }

    private void FixedUpdate()
    {
        // 移動（しゃがみ中は速度半減）
        float speed = isCrouching ? moveSpeed * 0.5f : moveSpeed;
        rb.velocity = new Vector2(moveInput * speed, rb.velocity.y);
    }

    // 前方にOverlapBoxを出し、当たったEnemyにダメージを与える
    private void WhipAttack()
    {
        whipCooldown = whipCooldownTime;
        Vector2 center = (Vector2)transform.position + Vector2.right * facing * 1.0f;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(1.8f, 0.8f), 0f, enemyLayer);
        foreach (Collider2D hit in hits)
        {
            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy != null) enemy.TakeDamage(whipDamage);
            Candle candle = hit.GetComponent<Candle>();
            if (candle != null) candle.TakeDamage(whipDamage);
        }
    }

    // 被弾処理：無敵中は無効、ノックバック＋1秒無敵＋HP減少
    public void TakeDamage(int damage, Vector2 sourcePosition)
    {
        if (IsInvincible) return;
        float dir = transform.position.x < sourcePosition.x ? -1f : 1f;
        rb.velocity = new Vector2(dir * 6f, 5f);
        invincibleTimer = 1f;
        if (GameManager.Instance != null) GameManager.Instance.DamagePlayer(damage);
    }
}
