using UnityEngine;

// アイテム拾得：種類ごとに回復／得点。上下に漂い、横回転っぽく伸縮する
public class Pickup : MonoBehaviour
{
    public enum Kind
    {
        Heart,    // HP+2＋弾薬1
        Score,    // 旧互換（200点）
        Coin,     // 100点
        GemRed,   // 500点
        GemBlue,  // 300点
        Meat,     // HP+8
        Potion,   // HP全回復
        MoneyBag, // 1000点
        Cross,    // サブウェポン「十字架」を装備
        Key,      // 300点
        Axe,      // サブウェポン「斧」を装備
        HolyWater // サブウェポン「聖水」を装備
    }

    public Kind kind = Kind.Heart; // 種類（生成時に設定）

    private Vector3 basePosition;
    private float elapsed;
    private float lifeTimer;
    private bool landed;

    // 種類に対応するアセット名
    public static string SpriteNameFor(Kind kind)
    {
        switch (kind)
        {
            case Kind.Coin: return "coin";
            case Kind.GemRed: return "gem_red";
            case Kind.GemBlue: return "gem_blue";
            case Kind.Meat: return "meat";
            case Kind.Potion: return "potion";
            case Kind.MoneyBag: return "money_bag";
            case Kind.Cross: return "cross";
            case Kind.Axe: return "axe";
            case Kind.HolyWater: return "holy_water";
            case Kind.Key: return "key";
            default: return "heart_big";
        }
    }

    private void Start()
    {
        basePosition = transform.position;
        elapsed = Random.value * Mathf.PI * 2f; // 位相をずらして一斉に揺れないように
    }

    // 地面があるか（落下停止判定）
    private bool HasGroundBelow()
    {
        RaycastHit2D[] hits = Physics2D.RaycastAll(
            transform.position, Vector2.down, 0.6f);
        foreach (RaycastHit2D hit in hits)
        {
            if (hit.collider == null || hit.collider.isTrigger) continue;
            string n = hit.collider.gameObject.name;
            if (n == "Ground" || n == "Platform" || n == "BreakableWall")
                return true;
        }
        return false;
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        lifeTimer += Time.deltaTime;
        if (lifeTimer > 14f) { Destroy(gameObject); return; } // 放置アイテムは消える
        // 空中ドロップは地面まで落ちてから漂う
        if (!landed)
        {
            if (HasGroundBelow() || basePosition.y <= 1.2f) landed = true;
            else
            {
                basePosition += Vector3.down * (2.6f * Time.deltaTime);
                if (basePosition.y < 1.2f) basePosition.y = 1.2f;
            }
        }
        transform.position = basePosition
            + Vector3.up * (Mathf.Sin(elapsed * 3f) * 0.12f);
        float squeeze = 0.75f + 0.25f * Mathf.Abs(Mathf.Cos(elapsed * 2.4f));
        transform.localScale = new Vector3(squeeze, 1f, 1f);
    }

    // プレイヤーが触れたら効果を発動して消える
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        GameManager gm = GameManager.Instance;
        if (gm == null || !gm.IsPlaying) return;
        switch (kind)
        {
            case Kind.Heart: Heal(gm, 2); gm.AddHearts(1); break;
            case Kind.Meat: Heal(gm, 8); break;
            case Kind.Potion: Heal(gm, gm.maxHp); break;
            case Kind.Coin: gm.AddScore(100); break;
            case Kind.GemBlue: gm.AddScore(300); break;
            case Kind.Key: gm.AddScore(300); break;
            case Kind.GemRed: gm.AddScore(500); break;
            case Kind.Cross: gm.EquipSubweapon(SubweaponKind.Cross); gm.AddHearts(2); break;
            case Kind.Axe: gm.EquipSubweapon(SubweaponKind.Axe); gm.AddHearts(2); break;
            case Kind.HolyWater: gm.EquipSubweapon(SubweaponKind.HolyWater); gm.AddHearts(2); break;
            case Kind.MoneyBag: gm.AddScore(1000); break;
            default: gm.AddScore(200); break;
        }
        SoundManager.Play("pickup");
        EffectPlayer.Play("soul", 3, transform.position, 0.5f, 0.7f, 0.6f);
        Destroy(gameObject);
    }

    private static void Heal(GameManager gm, int amount)
    {
        gm.hp = Mathf.Min(gm.maxHp, gm.hp + amount);
    }
}
