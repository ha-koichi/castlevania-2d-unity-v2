using UnityEngine;

// ステージギミック：壊せる壁・宝箱・トゲ・チェックポイント

// 壊せる壁：鞭で壊すとアイテムが出る
public class BreakableWall : MonoBehaviour
{
    private int hp = 2;

    public void TakeDamage(int damage)
    {
        hp -= damage;
        SoundManager.Play("hit");
        if (hp > 0) return;
        EffectPlayer.Play("dust", 3, transform.position, 0.5f, 1.4f);
        EffectPlayer.Play("explosion", 4, transform.position, 0.35f, 0.9f);
        if (GameManager.Instance != null)
            GameManager.Instance.SpawnItem(Pickup.Kind.Meat, transform.position);
        Destroy(gameObject);
    }
}

// 宝箱：触れると開いてお宝が出る
public class TreasureChest : MonoBehaviour
{
    private bool opened;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (opened || !other.CompareTag("Player")) return;
        opened = true;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Sprite open = AssetFactory.Get("chest_open");
        if (sr != null && open != null) sr.sprite = open;
        SoundManager.Play("pickup");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(1000);
            GameManager.Instance.ShowMessage("宝箱から1000点！");
            GameManager.Instance.SpawnItem(Pickup.Kind.GemRed,
                transform.position + Vector3.up * 0.8f);
        }
    }
}

// トゲ床：触れるとダメージ＋ノックバック（PlayerController側の無敵で連続防止）
public class Spikes : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
            player.TakeDamage(2, transform.position + Vector3.down);
    }
}

// チェックポイント旗：触れると落下時の復帰地点になる
public class Checkpoint : MonoBehaviour
{
    private bool activated;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated || !other.CompareTag("Player")) return;
        activated = true;
        LevelBuilder.RespawnPoint = transform.position + Vector3.up * 0.5f;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(1f, 0.9f, 0.4f, 1f); // 金色に光る
        SoundManager.Play("select");
        if (GameManager.Instance != null)
            GameManager.Instance.ShowMessage("チェックポイント！");
    }
}
