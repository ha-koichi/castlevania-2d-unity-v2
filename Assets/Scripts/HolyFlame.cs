using System.Collections.Generic;
using UnityEngine;

// サブウェポンの種類（斧・聖水・十字架）。ハート弾薬を1つ消費して使う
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
        // スケール込みで約0.9x1.6になるよう逆算
        col.size = new Vector2(1f, 1f);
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
            {
                if (enemy == null) { inside.Remove(enemy); continue; }
                enemy.TakeDamage(1);
            }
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
