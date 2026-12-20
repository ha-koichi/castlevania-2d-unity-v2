using System.Collections.Generic;
using UnityEngine;

// サブウェポンの種類（斧・聖水・十字架）。ハート弾薬を1つ消費して使う
public class EnemyProjectile : MonoBehaviour
{
    private int damage = 1;
    private float elapsed;
    private bool groundHug; // 衝撃波：地面を這い、地形で消えない

    // 骨を放物線で投げる
    public static void ThrowBone(Vector3 position, Vector2 velocity)
    {
        Spawn("bone", position, velocity, 1.4f, 1, Color.white);
    }

    // 火球を直進させる（アニメーション付き）
    public static void ShootFireball(Vector3 position, Vector2 velocity)
    {
        GameObject go = Spawn("fireball_0", position, velocity, 0f, 2, Color.white);
        if (go == null) return;
        SpriteAnimator animator = go.AddComponent<SpriteAnimator>();
        animator.Play(AssetFactory.Frames("fireball", 2), 8f);
        SpriteRenderer sr = go.GetComponent<SpriteRenderer>();
        if (sr != null) sr.flipX = velocity.x < 0f;
    }

    // 地面を這う衝撃波（ボスの叩きつけ）
    public static void ShootShockwave(Vector3 position, float speedX)
    {
        GameObject go = Spawn("fireball_0", position,
            new Vector2(speedX, 0f), 0f, 2, new Color(1f, 0.75f, 0.4f));
        if (go == null) return;
        go.transform.localScale = new Vector3(1.2f, 0.9f, 1f);
        EnemyProjectile projectile = go.GetComponent<EnemyProjectile>();
        projectile.groundHug = true;
    }

    private static GameObject Spawn(string spriteName, Vector3 position,
        Vector2 velocity, float gravity, int damage, Color tint)
    {
        Sprite sprite = AssetFactory.Get(spriteName);
        if (sprite == null) return null;
        GameObject go = new GameObject("EnemyProjectile");
        go.transform.position = position;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = tint;
        sr.sortingOrder = 15;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = gravity;
        rb.freezeRotation = true;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.velocity = velocity;
        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.3f;
        col.isTrigger = true;
        EnemyProjectile projectile = go.AddComponent<EnemyProjectile>();
        projectile.damage = damage;
        return go;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (!groundHug) transform.Rotate(0f, 0f, 540f * Time.deltaTime);
        else if (elapsed > 1.6f) Destroy(gameObject);
        if (elapsed > 4f || transform.position.y < -8f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null && player.IsInvincible) return; // 無敵中は素通り
            if (player != null) player.TakeDamage(damage, transform.position);
            Destroy(gameObject);
            return;
        }
        Candle candle = other.GetComponent<Candle>();
        if (candle != null)
        {
            candle.TakeDamage(1);
            Destroy(gameObject);
            return;
        }
        // 地面に当たったら消える（敵同士は素通り、衝撃波は壁でのみ消える）
        if (groundHug)
        {
            string n = other.gameObject.name;
            if (!other.isTrigger && (n == "StageWall" || n == "BreakableWall"))
                Destroy(gameObject);
            return;
        }
        if (other.GetComponent<Enemy>() == null
            && other.GetComponent<Pickup>() == null
            && !other.isTrigger)
            Destroy(gameObject);
    }
}
