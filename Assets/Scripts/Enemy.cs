using UnityEngine;

// 敵の抽象基底クラス：HP管理・被ダメージ・死亡時の処理を共通化する
public abstract class Enemy : MonoBehaviour
{
    [SerializeField] protected int maxHp = 3;        // 最大HP
    [SerializeField] protected int scoreValue = 100; // 倒した時のスコア
    [SerializeField] protected int contactDamage = 1; // 接触ダメージ

    protected int hp;               // 現在HP
    protected Rigidbody2D rb;       // 移動用
    protected Transform player;     // プレイヤーへの参照

    protected virtual void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        hp = maxHp;
    }

    protected virtual void Start()
    {
        // プレイヤーをタグで探す（いなければnullのまま）
        GameObject playerObj = GameObject.FindWithTag("Player");
        if (playerObj != null) player = playerObj.transform;
    }

    // ダメージを受ける。HPが0以下になったら死亡する
    public virtual void TakeDamage(int damage)
    {
        hp -= damage;
        if (hp <= 0) Die();
    }

    // 死亡処理：スコア加算＋30%でハートドロップ＋自身を消去
    protected virtual void Die()
    {
        if (GameManager.Instance != null)
        {
            GameManager.Instance.AddScore(scoreValue);
            if (Random.value < 0.3f)
                GameManager.Instance.SpawnHeart(transform.position);
        }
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

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryDamagePlayer(other.gameObject);
    }
}
