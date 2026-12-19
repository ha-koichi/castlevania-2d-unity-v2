using UnityEngine;

// 蜘蛛：天井から糸でぶら下がり、プレイヤーが真下に来たら降りてくる
public class SpiderEnemy : Enemy
{
    [SerializeField] private float dropSpeed = 3.2f;  // 降下速度
    [SerializeField] private float riseSpeed = 1.4f;  // 上昇速度
    [SerializeField] private float dropRange = 1.6f;  // 反応する横距離
    [SerializeField] private float dropDepth = 3.2f;  // 降りる深さ

    private float homeY;
    private bool dropping;
    private LineRenderer thread;

    protected override void Awake()
    {
        base.Awake();
        maxHp = 2;
        scoreValue = 150;
        contactDamage = 1;
        hp = maxHp;
        homeY = transform.position.y;
        if (rb != null) rb.gravityScale = 0f;
        // 糸を線で描く
        thread = gameObject.AddComponent<LineRenderer>();
        thread.positionCount = 2;
        thread.startWidth = 0.03f;
        thread.endWidth = 0.03f;
        Shader shader = Shader.Find("Sprites/Default");
        if (shader != null) thread.material = new Material(shader);
        thread.startColor = new Color(0.8f, 0.8f, 0.9f, 0.7f);
        thread.endColor = new Color(0.8f, 0.8f, 0.9f, 0.7f);
        thread.sortingOrder = -3;
    }

    private void OnDestroy()
    {
        if (thread != null && thread.material != null)
            Destroy(thread.material);
    }

    private void Update()
    {
        CheckFall();
        if (rb == null) return;
        float targetY = homeY;
        if (player != null
            && Mathf.Abs(player.position.x - transform.position.x) < dropRange
            && player.position.y < transform.position.y)
            dropping = true;
        if (dropping)
        {
            targetY = Mathf.Max(homeY - dropDepth, 1.3f); // 地上のプレイヤーに届く高さまで
            if (transform.position.y <= targetY + 0.05f) dropping = false;
        }
        float speed = dropping ? dropSpeed : riseSpeed;
        float newY = Mathf.MoveTowards(transform.position.y, targetY, speed * Time.deltaTime);
        rb.velocity = new Vector2(0f, (newY - transform.position.y) / Mathf.Max(Time.deltaTime, 0.001f));
        if (thread != null)
        {
            thread.SetPosition(0, new Vector3(transform.position.x, homeY + 2f, 0f));
            thread.SetPosition(1, transform.position + Vector3.up * 0.3f);
        }
    }
}
