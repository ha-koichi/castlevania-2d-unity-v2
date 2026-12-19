using System.Collections;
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
    private float whipAnimTimer;      // 鞭アニメーションの残り時間
    private float walkAnimTimer;      // 歩行アニメーションの経過時間
    private bool wasGrounded = true;  // 着地検出用
    private float knockbackTimer;     // ノックバック中は入力で速度を上書きしない
    private float subweaponCooldown;  // サブウェポンの連射防止
    private static readonly Collider2D[] groundHits = new Collider2D[8];

    public int Facing => facing;      // 他スクリプトから向きを読む用
    public bool IsInvincible => invincibleTimer > 0f;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        // タイトル／クリア画面中は操作を受け付けない（アニメーションだけ更新）
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying)
        {
            moveInput = 0f;
            UpdateAnimation();
            return;
        }
        // 穴に落ちたらダメージ＋復帰地点へ戻る
        if (transform.position.y < -6f)
        {
            transform.position = LevelBuilder.RespawnPoint;
            rb.velocity = Vector2.zero;
            invincibleTimer = 1f;
            SoundManager.Play("hurt");
            if (GameManager.Instance != null)
                GameManager.Instance.DamagePlayer(2);
            return;
        }
        // 地面判定（OverlapCircle）。自分のコライダーは除外する（自分の真下だと常に接地扱いになるため）
        Vector2 checkPos = groundCheck != null
            ? (Vector2)groundCheck.position
            : (Vector2)transform.position + Vector2.down * 0.5f;
        isGrounded = false;
        int hitCount = Physics2D.OverlapCircleNonAlloc(
            checkPos, 0.15f, groundHits, groundLayer);
        for (int i = 0; i < hitCount; i++)
        {
            Collider2D hit = groundHits[i];
            if (hit == null || hit.gameObject == gameObject || hit.isTrigger)
                continue;
            string n = hit.gameObject.name;
            if (n != "Ground" && n != "Platform" && n != "BreakableWall")
                continue;
            // すり抜け足場は落下中かつ上面付近のときだけ接地
            if (n == "Platform" && rb.velocity.y > 0.5f) continue;
            isGrounded = true;
            break;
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
            SoundManager.Play("jump");
            EffectPlayer.Play("dust", 3,
                transform.position + Vector3.down * 0.4f, 0.35f, 0.8f);
        }

        // 鞭攻撃（XキーまたはJキー、クールダウンあり）
        whipCooldown -= Time.deltaTime;
        bool upHeld = Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W);
        if (((Input.GetKeyDown(KeyCode.X) && !upHeld) || Input.GetKeyDown(KeyCode.J))
            && whipCooldown <= 0f)
        {
            WhipAttack();
        }

        // サブウェポン（Cキー、または↑＋X）。ハート弾薬を1つ消費
        bool subweaponInput = Input.GetKeyDown(KeyCode.C)
            || ((Input.GetKey(KeyCode.UpArrow) || Input.GetKey(KeyCode.W))
                && Input.GetKeyDown(KeyCode.X));
        subweaponCooldown -= Time.deltaTime;
        if (subweaponInput && subweaponCooldown <= 0f && GameManager.Instance != null
            && GameManager.Instance.subweapon != SubweaponKind.None
            && GameManager.Instance.hearts > 0)
        {
            subweaponCooldown = 0.35f;
            GameManager.Instance.AddHearts(-1);
            SubweaponProjectile.Throw(GameManager.Instance.subweapon,
                transform.position, facing);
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

        UpdateAnimation();
    }

    // 状態に応じてアセットパックのフレームを切り替える
    private void UpdateAnimation()
    {
        if (spriteRenderer == null) return;
        spriteRenderer.flipX = facing < 0;

        // 着地した瞬間に土煙
        if (isGrounded && !wasGrounded)
            EffectPlayer.Play("dust", 3,
                transform.position + Vector3.down * 0.4f, 0.35f, 0.9f);
        wasGrounded = isGrounded;

        Sprite frame = null;
        if (invincibleTimer > 0.7f)
        {
            frame = AssetFactory.Get("player_hurt");
        }
        else if (whipAnimTimer > 0f)
        {
            whipAnimTimer -= Time.deltaTime;
            // 構え→打撃→振り抜きの3段
            int step = whipAnimTimer > 0.14f ? 0 : whipAnimTimer > 0.07f ? 1 : 2;
            frame = AssetFactory.Get("player_whip_" + step);
        }
        else if (!isGrounded)
        {
            frame = AssetFactory.Get("player_jump");
        }
        else if (isCrouching)
        {
            frame = AssetFactory.Get("player_crouch");
        }
        else if (moveInput != 0f)
        {
            walkAnimTimer += Time.deltaTime;
            int step = Mathf.FloorToInt(walkAnimTimer * 9f) % 4;
            frame = AssetFactory.Get("player_walk_" + step);
        }
        else
        {
            walkAnimTimer = 0f;
            frame = AssetFactory.Get("player_idle");
        }
        if (frame != null) spriteRenderer.sprite = frame;
    }

    private void FixedUpdate()
    {
        // ノックバック中は横速度を保持する
        if (knockbackTimer > 0f)
        {
            knockbackTimer -= Time.fixedDeltaTime;
            return;
        }
        // 移動（しゃがみ中は速度半減）
        float speed = isCrouching ? moveSpeed * 0.5f : moveSpeed;
        rb.velocity = new Vector2(moveInput * speed, rb.velocity.y);
    }

    // 前方にOverlapBoxを出し、当たったEnemyにダメージを与える
    private void WhipAttack()
    {
        whipCooldown = whipCooldownTime;
        whipAnimTimer = 0.21f;
        SoundManager.Play("whip");
        SpawnWhipEffect();
        Vector2 center = (Vector2)transform.position + Vector2.right * facing * 1.0f;
        Collider2D[] hits = Physics2D.OverlapBoxAll(center, new Vector2(1.8f, 1.3f), 0f, enemyLayer);
        foreach (Collider2D hit in hits)
        {
            // 壁の向こう側には当たらない
            if (IsBlockedByWall(hit.transform.position)) continue;
            Enemy enemy = hit.GetComponent<Enemy>();
            if (enemy != null)
            {
                enemy.TakeDamage(whipDamage);
                SpawnHitSpark(hit.transform.position);
            }
            Candle candle = hit.GetComponent<Candle>();
            if (candle != null)
            {
                candle.TakeDamage(whipDamage);
                SpawnHitSpark(hit.transform.position);
            }
            BreakableWall wall = hit.GetComponent<BreakableWall>();
            if (wall != null)
            {
                wall.TakeDamage(whipDamage);
                SpawnHitSpark(hit.transform.position);
            }
        }
    }

    // --- 攻撃エフェクト（画像アセットなしで手続き生成する斬撃＋火花） ---
    private static Sprite whipSprite;
    private static Sprite sparkSprite;

    private void SpawnWhipEffect()
    {
        GameObject go = new GameObject("WhipEffect");
        go.transform.position = transform.position
            + Vector3.right * facing * 1.0f + Vector3.up * 0.15f;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        Sprite slash = AssetFactory.Get("slash_big");
        sr.sprite = slash != null ? slash : GetWhipSprite();
        sr.sortingOrder = 20;
        sr.color = new Color(1f, 0.95f, 0.65f, 0.95f);
        StartCoroutine(AnimateWhipEffect(go, sr));
    }

    private IEnumerator AnimateWhipEffect(GameObject go, SpriteRenderer sr)
    {
        const float duration = 0.18f;
        float elapsed = 0f;
        while (elapsed < duration && go != null)
        {
            float rate = elapsed / duration;
            float angle = Mathf.Lerp(40f, -45f, rate) * facing;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            float scale = Mathf.Lerp(0.85f, 1.3f, rate);
            go.transform.localScale = new Vector3(scale * facing, scale, 1f);
            Color c = sr.color;
            c.a = 0.95f * (1f - rate * rate);
            sr.color = c;
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    private void SpawnHitSpark(Vector3 position)
    {
        GameObject go = new GameObject("HitSpark");
        go.transform.position = position;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = GetSparkSprite();
        sr.sortingOrder = 21;
        sr.color = new Color(1f, 0.85f, 0.35f, 1f);
        StartCoroutine(AnimateHitSpark(go, sr));
    }

    private IEnumerator AnimateHitSpark(GameObject go, SpriteRenderer sr)
    {
        const float duration = 0.22f;
        float elapsed = 0f;
        while (elapsed < duration && go != null)
        {
            float rate = elapsed / duration;
            float scale = Mathf.Lerp(0.35f, 0.95f, rate);
            go.transform.localScale = new Vector3(scale, scale, 1f);
            go.transform.rotation = Quaternion.Euler(0f, 0f, rate * 70f);
            Color c = sr.color;
            c.a = 1f - rate;
            sr.color = c;
            elapsed += Time.deltaTime;
            yield return null;
        }
        if (go != null) Destroy(go);
    }

    // 三日月状の斬撃スプライトを生成する（中心が太く両端が細い弧）
    private static Sprite GetWhipSprite()
    {
        if (whipSprite != null) return whipSprite;
        const int width = 128;
        const int height = 80;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                float u = (x / (float)(width - 1)) * 2f - 1f;
                float v = (y / (float)(height - 1)) * 2f - 1f;
                float curve = 0.7f * u * u - 0.3f;
                float thickness = 0.12f * (1f - Mathf.Abs(u)) + 0.02f;
                float distance = Mathf.Abs(v - curve);
                float alpha = Mathf.Clamp01(1f - distance / thickness);
                alpha *= alpha;
                Color color = Color.Lerp(
                    new Color(1f, 0.75f, 0.3f, 0f),
                    new Color(1f, 1f, 0.95f, 1f),
                    alpha);
                color.a = alpha;
                texture.SetPixel(x, y, color);
            }
        }
        texture.Apply();
        whipSprite = Sprite.Create(texture,
            new Rect(0f, 0f, width, height), new Vector2(0.5f, 0.5f), 64f);
        return whipSprite;
    }

    // 星型の火花スプライトを生成する
    private static Sprite GetSparkSprite()
    {
        if (sparkSprite != null) return sparkSprite;
        const int size = 64;
        Texture2D texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
        texture.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float u = (x / (float)(size - 1)) * 2f - 1f;
                float v = (y / (float)(size - 1)) * 2f - 1f;
                float radius = Mathf.Sqrt(u * u + v * v);
                float angle = Mathf.Atan2(v, u);
                float ray = Mathf.Pow(Mathf.Abs(Mathf.Cos(angle * 4f)), 6f);
                float alpha = Mathf.Clamp01(ray * (1f - radius) + Mathf.Clamp01(1f - radius * 3f));
                Color color = Color.Lerp(
                    new Color(1f, 0.6f, 0.15f, 0f),
                    new Color(1f, 1f, 0.9f, 1f),
                    alpha);
                color.a = alpha;
                texture.SetPixel(x, y, color);
            }
        }
        texture.Apply();
        sparkSprite = Sprite.Create(texture,
            new Rect(0f, 0f, size, size), new Vector2(0.5f, 0.5f), 64f);
        return sparkSprite;
    }

    // 対象との間に地形の壁があるか
    private bool IsBlockedByWall(Vector3 targetPos)
    {
        Vector2 origin = transform.position;
        Vector2 delta = (Vector2)targetPos - origin;
        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin, delta.normalized, delta.magnitude);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            string n = hit.collider.gameObject.name;
            if (n == "Ground" || n == "StageWall") return true;
        }
        return false;
    }

    // 被弾処理：無敵中は無効、ノックバック＋1秒無敵＋HP減少
    public void TakeDamage(int damage, Vector2 sourcePosition)
    {
        if (IsInvincible) return;
        if (GameManager.Instance != null && !GameManager.Instance.IsPlaying) return;
        if (GameManager.Instance != null)
            GameManager.Instance.damageTakenThisStage = true;
        knockbackTimer = 0.25f;
        CameraFollow.Shake(0.22f, 0.3f);
        JuiceEffects.Flash(new Color(1f, 0.1f, 0.1f, 0.28f), 0.3f);
        JuiceEffects.Burst(transform.position,
            new Color(1f, 0.35f, 0.35f), 10, 3f);
        float dir = transform.position.x < sourcePosition.x ? -1f : 1f;
        rb.velocity = new Vector2(dir * 6f, 5f);
        invincibleTimer = 1f;
        SoundManager.Play("hurt");
        if (GameManager.Instance != null) GameManager.Instance.DamagePlayer(damage);
    }
}
