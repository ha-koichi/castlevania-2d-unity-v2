using UnityEngine;

// アイテム拾得：ハートは回復、スコアは得点
public class Pickup : MonoBehaviour
{
    public enum Kind { Heart, Score } // アイテムの種類

    public Kind kind = Kind.Heart; // 種類（Inspectorで設定）

    // プレイヤーが触れたら効果を発動して消える
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        if (GameManager.Instance == null) return;
        if (kind == Kind.Heart)
        {
            // HPを4回復（最大HPを超えない）
            GameManager.Instance.hp = Mathf.Min(
                GameManager.Instance.maxHp, GameManager.Instance.hp + 4);
        }
        else
        {
            GameManager.Instance.AddScore(200);
        }
        Destroy(gameObject);
    }
}
