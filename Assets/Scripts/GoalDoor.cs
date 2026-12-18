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
        if (GameManager.Instance != null)
            GameManager.Instance.StageClear();
    }
}
