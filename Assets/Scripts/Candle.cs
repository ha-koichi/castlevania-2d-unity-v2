using UnityEngine;

// キャンドル：鞭で壊すとスコアが入り、50%でアイテムを落とす
public class Candle : MonoBehaviour
{
    private int hp = 1; // HP1（鞭1発で壊れる）
    private bool broken; // 二重破壊防止

    // 鞭などからダメージを受ける
    public void TakeDamage(int damage)
    {
        if (broken) return;
        hp -= damage;
        if (hp > 0) return;
        broken = true;
        Achievements.Increment("candles", 50, "candles_50");
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(50);
            if (Random.value < 0.5f)
                GameManager.Instance.SpawnRandomItem(transform.position);
        }
        Destroy(gameObject);
    }
}
