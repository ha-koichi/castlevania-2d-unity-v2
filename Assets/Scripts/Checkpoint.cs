using UnityEngine;

// ステージギミック：壊せる壁・宝箱・トゲ・チェックポイント

// 壊せる壁：鞭で壊すとアイテムが出る
public class Checkpoint : MonoBehaviour
{
    private bool activated;

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (activated || !other.CompareTag("Player")) return;
        activated = true;
        if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
        LevelBuilder.RespawnPoint = transform.position + Vector3.up * 0.5f;
        // 死亡再開時もここから始める
        LevelBuilder.CheckpointStage = GameManager.Instance.stageNumber;
        LevelBuilder.CheckpointPoint = LevelBuilder.RespawnPoint;
        SpriteRenderer sr = GetComponent<SpriteRenderer>();
        if (sr != null) sr.color = new Color(1f, 0.9f, 0.4f, 1f); // 金色に光る
        SoundManager.Play("select");
        JuiceEffects.Burst(transform.position, new Color(0.5f, 1f, 0.6f), 16, 3f);
        if (GameManager.Instance != null)
            GameManager.Instance.ShowMessage("チェックポイント！");
    }
}
