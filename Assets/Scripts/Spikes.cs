using UnityEngine;

// ステージギミック：壊せる壁・宝箱・トゲ・チェックポイント

// 壊せる壁：鞭で壊すとアイテムが出る
public class Spikes : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other) { TryHurt(other); }
    private void OnTriggerStay2D(Collider2D other) { TryHurt(other); }

    private void TryHurt(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerController player = other.GetComponent<PlayerController>();
        if (player != null)
            player.TakeDamage(2, transform.position + Vector3.down);
    }
}
