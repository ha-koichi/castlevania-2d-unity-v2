using UnityEngine;

// メデューサ頭：画面を横切りながら大きく上下にうねる
public class MedusaEnemy : Enemy
{
    [SerializeField] private float speed = 1.6f;     // 横移動速度
    [SerializeField] private float amplitude = 1.2f; // うねりの大きさ
    [SerializeField] private float frequency = 1.6f; // うねりの速さ

    private float elapsed;
    private int direction = -1; // 最初は左へ

    protected override void Awake()
    {
        base.Awake();
        maxHp = 1;
        scoreValue = 100;
        contactDamage = 1;
        hp = maxHp;
        if (rb != null) rb.gravityScale = 0f;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (rb == null) return;
        // ステージ端（x=0〜29）で折り返す
        if (transform.position.x < 1f) direction = 1;
        if (transform.position.x > 28f) direction = -1;
        float sineY = Mathf.Cos(elapsed * frequency * Mathf.PI) * amplitude;
        rb.velocity = new Vector2(direction * speed, sineY);
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = direction < 0f;
    }
}
