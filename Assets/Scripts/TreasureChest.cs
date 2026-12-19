using UnityEngine;

// ステージギミック：壊せる壁・宝箱・トゲ・チェックポイント

// 壊せる壁：鞭で壊すとアイテムが出る
public class TreasureChest : MonoBehaviour
{
    private bool opened;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (opened || !other.CompareTag("Player")) return;
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
        opened = true;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Sprite open = AssetFactory.Get("chest_open");
        if (sr != null && open != null) sr.sprite = open;
        SoundManager.Play("pickup");
        JuiceEffects.Burst(transform.position, new Color(1f, 0.85f, 0.3f), 20, 3.5f);
        Achievements.Unlock("chest");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(1000);
            GameManager.Instance.ShowMessage("宝箱から1000点！");
            GameManager.Instance.SpawnItem(Pickup.Kind.GemRed,
                transform.position + Vector3.up * 0.8f);
        }
    }
}
