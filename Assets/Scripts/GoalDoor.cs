using UnityEngine;

// ゴール扉：プレイヤーが触れるとステージクリア（1回だけ）
public class GoalDoor : MonoBehaviour
{
    private bool cleared; // クリア済みか

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (cleared) return;
        if (!other.CompareTag("Player")) return;
        cleared = true;
        // 開いた扉の絵に切り替える
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        Sprite open = AssetFactory.Get("door_open");
        if (sr != null && open != null) sr.sprite = open;
        if (GameManager.Instance != null)
            GameManager.Instance.StageClear();
    }
}
