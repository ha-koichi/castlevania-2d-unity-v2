using System.Collections;
using UnityEngine;

// ボスの炎柱：地面に予告の光が出てから炎が噴き上がる
public class FlamePillar : MonoBehaviour
{
    public static void Spawn(float x)
    {
        GameObject go = new GameObject("FlamePillar");
        go.transform.position = new Vector3(x, 0.6f, 0f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        Sprite flame = AssetFactory.Get("fireball_0");
        sr.sprite = flame;
        sr.sortingOrder = 15;
        sr.color = new Color(1f, 0.5f, 0.2f, 0.35f); // 予告は薄い
        go.transform.localScale = new Vector3(1f, 0.3f, 1f);
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(0.8f, 2.4f);
        col.offset = new Vector2(0f, 0.9f);
        col.enabled = false; // 噴き上がるまで判定なし
        FlamePillar pillar = go.AddComponent<FlamePillar>();
        pillar.StartCoroutine(pillar.Run(sr, col));
    }

    private IEnumerator Run(SpriteRenderer sr, BoxCollider2D col)
    {
        // 予告（0.7秒）：点滅しながら少しずつ濃くなる
        float elapsed = 0f;
        while (elapsed < 0.7f)
        {
            elapsed += Time.deltaTime;
            Color c = sr.color;
            c.a = 0.25f + 0.35f * Mathf.Abs(Mathf.Sin(elapsed * 14f));
            sr.color = c;
            yield return null;
        }
        // 噴火
        SoundManager.Play("flame");
        sr.color = new Color(1f, 0.6f, 0.25f, 0.95f);
        transform.localScale = new Vector3(1.1f, 2.6f, 1f);
        transform.position += Vector3.up * 0.8f;
        col.enabled = true;
        JuiceEffects.Burst(transform.position,
            new Color(1f, 0.55f, 0.2f), 16, 3.5f);
        yield return new WaitForSeconds(0.55f);
        // 消える
        float fade = 0f;
        while (fade < 0.25f)
        {
            fade += Time.deltaTime;
            Color c = sr.color;
            c.a = 0.95f * (1f - fade / 0.25f);
            sr.color = c;
            yield return null;
        }
        Destroy(gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other) { TryHurt(other); }
    private void OnTriggerStay2D(Collider2D other) { TryHurt(other); }

    private void TryHurt(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null) player.TakeDamage(2, transform.position);
    }
}
