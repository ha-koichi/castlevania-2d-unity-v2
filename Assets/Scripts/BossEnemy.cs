using System.Collections;
using UnityEngine;

// ボス「月下の城主」：パターンAI
// 第1形態: テレポート / 3方向火球 / ジャンプ叩きつけ（衝撃波）
// 第2形態: 高速化＋コウモリ召喚＋炎柱（予告付き）
public class BossEnemy : Enemy
{
    public static BossEnemy Instance { get; private set; }
    public bool IsAggro { get; private set; } // プレイヤーが近づいたら戦闘開始
    private Vector3 homePosition;
    private SpriteAnimator animator;
    private bool wasGrounded = true;
    private bool phase2;
    private bool busy;          // アクション実行中
    private float actionTimer;  // 次のアクションまでの時間
    private int lastAction = -1;

    protected override void Awake()
    {
        base.Awake();
        // 最終ステージのボスは強化版
        maxHp = GameManager.Instance != null && GameManager.Instance.stageNumber >= 5 ? 26 : 16;
        scoreValue = 1000;
        contactDamage = 2;
        hp = maxHp;
        Instance = this;
        homePosition = transform.position;
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    protected override void Start()
    {
        base.Start();
        animator = GetComponent<SpriteAnimator>();
    }

    private void Update()
    {
        if (transform.position.y < -6f)
        {
            transform.position = homePosition;
            if (rb != null) rb.velocity = Vector2.zero;
        }
        if (!IsAggro)
        {
            if (PlayerInRange(11f)) StartBattle();
            else return;
        }
        bool grounded = rb != null && Mathf.Abs(rb.velocity.y) < 0.1f;
        if (animator != null && grounded != wasGrounded)
        {
            if (grounded) animator.Play(AssetFactory.Frames("boss_idle", 2), 2f);
            else animator.Show(AssetFactory.Get("boss_jump"));
        }
        wasGrounded = grounded;

        if (!phase2 && hp <= maxHp / 2) EnterPhase2();
        if (busy || player == null) return;
        actionTimer -= Time.deltaTime;
        if (actionTimer > 0f) return;
        actionTimer = phase2 ? Random.Range(1.4f, 2.0f) : Random.Range(2.0f, 2.8f);
        ChooseAction();
    }

    // 登場演出：咆哮・シェイク・専用BGM
    private void StartBattle()
    {
        IsAggro = true;
        SoundManager.Play("boss_roar");
        SoundManager.PlayBossBgm();
        CameraFollow.Shake(0.35f, 0.6f);
        JuiceEffects.Flash(new Color(0.5f, 0f, 0.2f, 0.35f), 0.4f);
        JuiceEffects.Burst(transform.position, new Color(0.7f, 0.3f, 1f), 24, 4.5f);
        if (GameManager.Instance != null)
            GameManager.Instance.ShowMessage("月下の城主が現れた！");
        actionTimer = 1.2f;
    }

    private void ChooseAction()
    {
        // 同じ技の連続を避けて抽選する
        int action;
        do { action = Random.Range(0, phase2 ? 5 : 3); }
        while (action == lastAction);
        lastAction = action;
        switch (action)
        {
            case 0: StartCoroutine(Teleport()); break;
            case 1: StartCoroutine(TripleFireball()); break;
            case 2: StartCoroutine(JumpSlam()); break;
            case 3: StartCoroutine(Summon()); break;
            case 4: StartCoroutine(FlamePillars()); break;
        }
    }

    // 消えてプレイヤーの近くに現れる
    private IEnumerator Teleport()
    {
        busy = true;
        SoundManager.Play("teleport");
        JuiceEffects.Burst(transform.position, new Color(0.6f, 0.4f, 1f), 18, 3f);
        Collider2D col = GetComponent<Collider2D>();
        if (col != null) col.enabled = false;
        if (rb != null) { rb.velocity = Vector2.zero; rb.simulated = false; }
        yield return Fade(1f, 0f, 0.25f);
        float side = Random.value < 0.5f ? -1f : 1f;
        float x = player != null
            ? Mathf.Clamp(player.position.x + side * Random.Range(2.5f, 4f),
                1f, LevelBuilder.StageWidth - 2f)
            : homePosition.x;
        transform.position = new Vector3(x, 1f, 0f);
        if (sr != null && player != null) sr.flipX = player.position.x < x;
        SoundManager.Play("teleport");
        JuiceEffects.Burst(transform.position, new Color(0.6f, 0.4f, 1f), 18, 3f);
        yield return Fade(0f, phase2 ? 1f : 1f, 0.25f);
        if (col != null) col.enabled = true;
        if (rb != null) rb.simulated = true;
        busy = false;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        if (sr == null) yield break;
        Color baseColor = phase2
            ? new Color(1f, 0.55f, 0.55f, 1f) : Color.white;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            Color c = baseColor;
            c.a = Mathf.Lerp(from, to, elapsed / duration);
            sr.color = c;
            yield return null;
        }
        Color done = baseColor;
        done.a = to;
        sr.color = done;
    }

    // 3方向火球
    private IEnumerator TripleFireball()
    {
        busy = true;
        if (player != null && sr != null)
            sr.flipX = player.position.x < transform.position.x;
        yield return new WaitForSeconds(0.35f); // 予備動作
        if (player != null)
        {
            Vector2 dir = ((Vector2)player.position + Vector2.up * 0.3f
                - (Vector2)transform.position).normalized;
            foreach (float angle in new float[] { -18f, 0f, 18f })
            {
                Vector2 shot = Quaternion.Euler(0f, 0f, angle) * dir;
                EnemyProjectile.ShootFireball(
                    transform.position + Vector3.up * 0.5f, shot * 5.5f);
            }
            SoundManager.Play("throw");
        }
        yield return new WaitForSeconds(0.4f);
        busy = false;
    }

    // ジャンプして叩きつけ、左右に衝撃波
    private IEnumerator JumpSlam()
    {
        busy = true;
        if (player == null || rb == null) { busy = false; yield break; }
        float dir = player.position.x >= transform.position.x ? 1f : -1f;
        if (sr != null) sr.flipX = dir < 0f;
        rb.velocity = new Vector2(dir * (phase2 ? 5.2f : 4f), 8.5f);
        // 着地を待つ
        yield return new WaitForSeconds(0.35f);
        float wait = 0f;
        while (rb != null && rb.velocity.y < 0f
            && transform.position.y > 1.15f && wait < 2f)
        {
            wait += Time.deltaTime;
            yield return null;
        }
        // 叩きつけ
        SoundManager.Play("slam");
        SoundManager.Play("shockwave");
        CameraFollow.Shake(0.4f, 0.45f);
        JuiceEffects.Burst(transform.position + Vector3.down * 0.5f,
            new Color(0.9f, 0.8f, 0.6f), 22, 4f);
        EffectPlayer.Play("dust", 3, transform.position + Vector3.down * 0.4f,
            0.5f, 1.8f);
        EnemyProjectile.ShootShockwave(
            transform.position + new Vector3(0.8f, -0.4f, 0f), 4.5f);
        EnemyProjectile.ShootShockwave(
            transform.position + new Vector3(-0.8f, -0.4f, 0f), -4.5f);
        yield return new WaitForSeconds(0.5f);
        busy = false;
    }

    // コウモリ召喚（第2形態）
    private IEnumerator Summon()
    {
        busy = true;
        SoundManager.Play("boss_roar");
        SummonBat();
        SummonBat();
        yield return new WaitForSeconds(0.6f);
        busy = false;
    }

    // 炎柱：プレイヤー位置に予告してから噴き上がる（第2形態）
    private IEnumerator FlamePillars()
    {
        busy = true;
        SoundManager.Play("warn");
        if (player != null)
        {
            float px = player.position.x;
            FlamePillar.Spawn(px);
            FlamePillar.Spawn(px - 2.2f);
            FlamePillar.Spawn(px + 2.2f);
        }
        yield return new WaitForSeconds(0.8f);
        busy = false;
    }

    private void EnterPhase2()
    {
        phase2 = true;
        contactDamage = 3;
        SoundManager.Play("boss_roar");
        CameraFollow.Shake(0.45f, 0.6f);
        JuiceEffects.Flash(new Color(1f, 0.2f, 0.2f, 0.4f), 0.35f);
        JuiceEffects.Burst(transform.position, new Color(1f, 0.4f, 0.3f), 30, 5f);
        EffectPlayer.Play("explosion", 4, transform.position, 0.6f, 2.2f);
        if (sr != null) sr.color = new Color(1f, 0.55f, 0.55f, 1f);
        if (GameManager.Instance != null)
            GameManager.Instance.ShowMessage("月下の城主が本気を出した！");
    }

    // 撃破演出：連続爆発＋ヒットストップ＋BGM復帰
    protected override void Die()
    {
        Achievements.Unlock("boss_down");
        JuiceEffects.HitStop(0.12f);
        CameraFollow.Shake(0.5f, 0.8f);
        JuiceEffects.Flash(new Color(1f, 1f, 1f, 0.5f), 0.4f);
        JuiceEffects.Burst(transform.position, new Color(1f, 0.8f, 0.4f), 40, 6f);
        EffectPlayer.Play("explosion", 4, transform.position, 0.8f, 2.6f);
        EffectPlayer.Play("soul", 3, transform.position, 1.4f, 1.4f, 1.8f);
        if (GameManager.Instance != null)
            SoundManager.PlayBgm(GameManager.Instance.stageNumber);
        base.Die();
    }

    private void SummonBat()
    {
        if (FindObjectsOfType<BatEnemy>().Length >= 3) return;
        Vector3 pos = transform.position + new Vector3(
            Random.Range(-3f, 3f), 2.5f, 0f);
        GameObject go = new GameObject("Bat");
        go.transform.position = pos;
        SpriteRenderer batSr = go.AddComponent<SpriteRenderer>();
        Sprite[] frames = AssetFactory.Frames("bat_flap", 4);
        batSr.sprite = frames[0];
        batSr.sortingOrder = 1;
        Rigidbody2D batRb = go.AddComponent<Rigidbody2D>();
        batRb.gravityScale = 0f;
        batRb.freezeRotation = true;
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = true; // 飛行敵はトリガー
        go.AddComponent<BatEnemy>();
        SpriteAnimator batAnimator = go.AddComponent<SpriteAnimator>();
        batAnimator.Play(frames, 10f);
        EffectPlayer.Play("soul", 3, pos, 0.5f, 0.9f, 0.4f);
    }
}
