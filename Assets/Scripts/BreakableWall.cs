using UnityEngine;

// ステージギミック：壊せる壁・宝箱・トゲ・チェックポイント

// 壊せる壁：鞭で壊すとアイテムが出る
public class BreakableWall : MonoBehaviour
{
    private int hp = 2;
    private bool broken;

    public void TakeDamage(int damage)
    {
        if (broken) return;
        hp -= damage;
        SoundManager.Play("hit");
        if (hp > 0) return;
        broken = true;
        Achievements.Unlock("wall");
        EffectPlayer.Play("dust", 3, transform.position, 0.5f, 1.4f);
        EffectPlayer.Play("explosion", 4, transform.position, 0.35f, 0.9f);
        if (GameManager.Instance != null)
            GameManager.Instance.SpawnItem(Pickup.Kind.Meat, transform.position);
        Destroy(gameObject);
    }
}
