using System.Collections.Generic;
using UnityEngine;

// サブウェポンの種類（斧・聖水・十字架）。ハート弾薬を1つ消費して使う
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
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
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
        // 地形に当たったら、聖水は炎柱、斧・十字架は消える（壁貫通防止）
        if (IsTerrain(other))
        {
            if (kind == SubweaponKind.HolyWater) Ignite();
            else Destroy(gameObject);
        }
    }

    private static bool IsTerrain(Collider2D col)
    {
        if (col == null || col.isTrigger) return false;
        string n = col.gameObject.name;
        return n == "Ground" || n == "Platform"
            || n == "BreakableWall" || n == "StageWall";
    }

    // 聖水の炎柱を出して消える
    private void Ignite()
    {
        HolyFlame.Spawn(transform.position);
        Destroy(gameObject);
    }
}
