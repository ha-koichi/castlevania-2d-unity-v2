using System.Collections.Generic;
using UnityEngine;

// サブウェポンの種類（斧・聖水・十字架）。ハート弾薬を1つ消費して使う
public enum SubweaponKind { None, Axe, HolyWater, Cross }

// サブウェポンの投擲物。斧は放物線、聖水は着弾で炎柱、十字架はブーメラン
public class SubweaponProjectile : MonoBehaviour
{
    private SubweaponKind kind;
    private Rigidbody2D rb;
    private int facing = 1;
    private float elapsed;
    private bool returning;
    private Transform player;
    private readonly HashSet<Enemy> hitEnemies = new HashSet<Enemy>();

    // プレイヤー位置から投げる
    public static void Throw(SubweaponKind kind, Vector3 position, int facing)
    {
        string spriteName = kind == SubweaponKind.Axe ? "axe"
            : kind == SubweaponKind.HolyWater ? "holy_water" : "cross";
        Sprite sprite = AssetFactory.Get(spriteName);
        if (sprite == null) return;
        GameObject go = new GameObject("Subweapon_" + kind);
        go.transform.position = position + Vector3.right * facing * 0.5f;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 15;
        Rigidbody2D rb = go.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        CircleCollider2D col = go.AddComponent<CircleCollider2D>();
        col.radius = 0.35f;
        col.isTrigger = true;
        SubweaponProjectile projectile = go.AddComponent<SubweaponProjectile>();
        projectile.kind = kind;
        projectile.rb = rb;
        projectile.facing = facing;
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) projectile.player = playerObj.transform;
        switch (kind)
        {
            case SubweaponKind.Axe:
                rb.gravityScale = 1.6f;
                rb.velocity = new Vector2(facing * 4.5f, 8.5f);
                break;
            case SubweaponKind.HolyWater:
                rb.gravityScale = 1.8f;
                rb.velocity = new Vector2(facing * 5f, 4f);
                break;
            case SubweaponKind.Cross:
                rb.gravityScale = 0f;
                rb.velocity = new Vector2(facing * 9f, 0f);
                break;
        }
        SoundManager.Play("throw");
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        // 斧と十字架は回転しながら飛ぶ
        if (kind != SubweaponKind.HolyWater)
            transform.Rotate(0f, 0f, -facing * 720f * Time.deltaTime);
        if (kind == SubweaponKind.Cross)
        {
            if (!returning && elapsed > 0.55f)
            {
                returning = true;
                hitEnemies.Clear(); // 帰り道でもう一度当たる
            }
            if (returning && player != null)
            {
                Vector2 toPlayer = ((Vector2)player.position
                    - (Vector2)transform.position).normalized;
                rb.velocity = toPlayer * 10f;
                if (Vector2.Distance(transform.position, player.position) < 0.6f)
                    Destroy(gameObject);
            }
        }
        if (elapsed > 4f || transform.position.y < -8f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player")) return;
        Enemy enemy = other.GetComponent<Enemy>();
        if (enemy != null)
        {
            if (hitEnemies.Contains(enemy)) return;
            hitEnemies.Add(enemy);
            enemy.TakeDamage(kind == SubweaponKind.HolyWater ? 1 : 2);
            if (kind == SubweaponKind.HolyWater) Ignite();
            return;
        }
        Candle candle = other.GetComponent<Candle>();
        if (candle != null)
        {
            candle.TakeDamage(1);
            return;
        }
        // 地面に当たった聖水は炎柱になる
        if (kind == SubweaponKind.HolyWater && other.GetComponent<Pickup>() == null)
            Ignite();
    }

    // 聖水の炎柱を出して消える
    private void Ignite()
    {
        HolyFlame.Spawn(transform.position);
        Destroy(gameObject);
    }
}

// 聖水の炎柱：一定時間その場で燃え続け、触れた敵に継続ダメージ
public class HolyFlame : MonoBehaviour
{
    private float elapsed;
    private float tickTimer;
    private readonly HashSet<Enemy> inside = new HashSet<Enemy>();

    public static void Spawn(Vector3 position)
    {
        GameObject go = new GameObject("HolyFlame");
        go.transform.position = position;
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = AssetFactory.Get("explosion_1");
        sr.color = new Color(0.55f, 0.8f, 1f, 0.9f); // 青い聖なる炎
        sr.sortingOrder = 14;
        go.transform.localScale = new Vector3(0.9f, 1.6f, 1f);
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.9f, 1.6f);
        go.AddComponent<HolyFlame>();
        SoundManager.Play("flame");
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        tickTimer += Time.deltaTime;
        // 炎のゆらめき
        float flicker = 1.5f + Mathf.Sin(elapsed * 18f) * 0.15f;
        transform.localScale = new Vector3(0.9f, flicker, 1f);
        if (tickTimer >= 0.35f)
        {
            tickTimer = 0f;
            foreach (Enemy enemy in new List<Enemy>(inside))
                if (enemy != null) enemy.TakeDamage(1);
        }
        if (elapsed > 1.4f) Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        Enemy enemy = other.GetComponent<Enemy>();
        if (enemy != null) inside.Add(enemy);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        Enemy enemy = other.GetComponent<Enemy>();
        if (enemy != null) inside.Remove(enemy);
    }
}

// 敵の投擲物（スケルトンの骨、ボスの火球）
public class EnemyProjectile : MonoBehaviour
{
    private int damage = 1;
    private float elapsed;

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
        transform.Rotate(0f, 0f, 540f * Time.deltaTime);
        if (elapsed > 4f || transform.position.y < -8f)
            Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerController player = other.GetComponent<PlayerController>();
            if (player != null) player.TakeDamage(damage, transform.position);
            Destroy(gameObject);
            return;
        }
        // 地面に当たったら消える（敵同士は素通り）
        if (other.GetComponent<Enemy>() == null
            && other.GetComponent<Pickup>() == null
            && !other.isTrigger)
            Destroy(gameObject);
    }
}
