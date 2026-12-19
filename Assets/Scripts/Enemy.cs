using System.Collections;
using UnityEngine;

// 敵の抽象基底クラス：HP管理・被ダメージ・死亡時の処理を共通化する
public abstract class Enemy : MonoBehaviour
{
    [SerializeField] protected int maxHp = 3;        // 最大HP
    [SerializeField] protected int scoreValue = 100; // 倒した時のスコア
    [SerializeField] protected int contactDamage = 1; // 接触ダメージ

    protected int hp;               // 現在HP
    public int Hp { get { return hp; } }
    public int MaxHp { get { return maxHp; } }
    protected Rigidbody2D rb;       // 移動用
    protected Transform player;     // プレイヤーへの参照
    protected SpriteRenderer sr;    // 描画（キャッシュ）
    private bool dead;              // 死亡処理の二重実行防止

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        hp = maxHp;
    }

    private bool scaled;
    protected virtual void Start()
    {
        // 難易度・周回による強化（サブクラスのAwakeで決まった値へ適用）
        if (!scaled && GameManager.Instance != null)
        {
            scaled = true;
            maxHp = Mathf.Max(1, Mathf.RoundToInt(
                maxHp * GameManager.Instance.EnemyHpMultiplier));
            hp = maxHp;
            contactDamage = Mathf.Max(1,
                contactDamage + GameManager.Instance.EnemyDamageBonus);
        }
        // プレイヤーをタグで探す（いなければnullのまま）
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    // ダメージを受ける。HPが0以下になったら死亡する
    public virtual void TakeDamage(int damage)
    {
        if (dead) return;
        hp -= damage;
        JuiceEffects.DamageNumber(transform.position + Vector3.up * 0.7f,
            damage, new Color(1f, 0.9f, 0.4f));
        SoundManager.Play("hit");
        if (hp <= 0) Die();
        else StartCoroutine(FlashHurt());
    }

    // 被弾時に一瞬赤く光る
    private int flashToken;
    private IEnumerator FlashHurt()
    {
        if (sr == null) yield break;
        int token = ++flashToken;
        Color original = sr.color;
        sr.color = new Color(1f, 0.35f, 0.35f, original.a);
        yield return new WaitForSeconds(0.09f);
        // 重なったフラッシュのうち最後のものだけ色を戻す
        if (sr != null && token == flashToken) sr.color = original;
    }

    // 死亡処理：スコア加算＋30%でハートドロップ＋自身を消去
    protected virtual void Die()
    {
        if (dead) return;
        dead = true;
        Achievements.IncrementKills();
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scoreValue);
            if (Random.value < 0.3f)
                GameManager.Instance.SpawnRandomItem(transform.position);
        }
        SoundManager.Play("explosion");
        JuiceEffects.Burst(transform.position,
            new Color(0.85f, 0.8f, 1f), 14, 3.5f);
        JuiceEffects.HitStop(0.045f);
        // 爆発＋魂が昇る死亡エフェクト
        EffectPlayer.Play("explosion", 4, transform.position, 0.4f, 1.2f);
        EffectPlayer.Play("soul", 3, transform.position, 0.9f, 0.9f, 1.2f);
        Destroy(gameObject);
    }

    // プレイヤーへの接触ダメージ（コライダー／トリガー両対応）
    protected void TryDamagePlayer(GameObject other)
    {
        if (!other.CompareTag("Player")) return;
        PlayerController playerController = other.GetComponent<PlayerController>();
        if (playerController != null)
            playerController.TakeDamage(contactDamage, transform.position);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    // 重なり続けても無敵明けに再ダメージ（敵の中で安全にならない）
    private void OnCollisionStay2D(Collision2D collision)
    {
        TryDamagePlayer(collision.gameObject);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other.gameObject);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryDamagePlayer(other.gameObject);
    }

    // 地形（地面・足場・壊せる壁）かどうか。レイ判定の誤認防止用
    protected static bool IsTerrain(Collider2D col)
    {
        if (col == null || col.isTrigger) return false;
        string n = col.gameObject.name;
        return n == "Ground" || n == "Platform" || n == "BreakableWall"
            || n == "StageWall";
    }

    // 前方に壁があるか（自分・敵・トリガーは無視）
    protected bool IsWallAhead(int direction)
    {
        Vector2 origin = (Vector2)transform.position
            + Vector2.right * direction * 0.55f + Vector2.up * 0.1f;
        RaycastHit2D[] hits = Physics2D.RaycastAll(
            origin, Vector2.right * direction, 0.25f);
        foreach (RaycastHit2D hit in hits)
            if (IsTerrain(hit.collider)) return true;
        return false;
    }

    // 前方下に地面がない（崖）か
    protected bool IsCliffAhead(int direction)
    {
        Vector2 origin = (Vector2)transform.position
            + Vector2.right * direction * 0.65f;
        RaycastHit2D[] hits = Physics2D.RaycastAll(origin, Vector2.down, 1.1f);
        foreach (RaycastHit2D hit in hits)
            if (IsTerrain(hit.collider)) return false;
        return true;
    }

    // プレイヤーが反応範囲内か（全域アグロ防止）
    protected bool PlayerInRange(float range)
    {
        if (player == null)
        {
            GameObject playerObj = GameObject.FindWithTag("Player");
            if (playerObj != null) player = playerObj.transform;
        }
        return player != null
            && Vector2.Distance(transform.position, player.position) <= range;
    }

    // 穴に落ちた敵は消す（ボスは上書きして復帰させる）
    protected void CheckFall()
    {
        if (transform.position.y < -8f) Destroy(gameObject);
    }
}
