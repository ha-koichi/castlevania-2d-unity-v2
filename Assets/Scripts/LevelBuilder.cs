using UnityEngine;

// 文字列マップからステージを組み立てる
// '#'地面 'P'プレイヤー 'S'スケルトン 'B'バット 'O'幽霊 'Z'ゾンビ
// 'A'鎧騎士 'M'メデューサ頭 'R'蜘蛛 'L'小鬼 'C'キャンドル 'G'ゴール 'X'ボス 'H'ハート
// '='すり抜け足場 '^'トゲ 'W'壊せる壁 'T'宝箱 'F'チェックポイント旗
// アセットパック導入後は、背景パララックス・装飾・タイルもここで配置する。
// マップはコードが正（publicにするとシーン保存値が上書きしてしまうためprivate）。
// スプライトはAssetFactory（埋め込みアセット）から取得し、
// 取得できない場合だけInspector設定／プレースホルダにフォールバックする。
public class LevelBuilder : MonoBehaviour
{
    public Sprite groundSprite, brickSprite; // 地面・予備の地面（フォールバック用）
    public Sprite playerSprite, skeletonSprite, batSprite; // プレイヤー・スケルトン・バット
    public Sprite candleSprite, doorSprite, bossSprite, heartSprite; // キャンドル・ゴール扉・ボス・ハート
    public GameObject playerPrefab; // プレイヤーのプレハブ（未設定可）

    // ステージ1のマップ（城門前・屋外）
    private string[] stage1Map = new string[]
    {
        "..............................",
        "..............................",
        "..............................",
        "......B.............B.........",
        "..............................",
        "..........C........C..........",
        "....S...P......S.........G....",
        "##############################"
    };

    // ステージ2のマップ（大広間・幽霊とゾンビ登場）
    private string[] stage2Map = new string[]
    {
        "..............................",
        "..............................",
        ".........B...............O....",
        "..........................B...",
        "......C.............C.........",
        "..............................",
        "....S.....P.Z...L..S.....G....",
        "##############################"
    };

    // ステージ3のマップ（玉座の間・鎧騎士とメデューサ頭＋ボス）
    private string[] stage3Map = new string[]
    {
        "..............................",
        "..............................",
        "...............M..............",
        ".........B....................",
        "......C.............C.........",
        "..............................",
        "....A.....P.S........X...G....",
        "##############################"
    };

    // ステージ4のマップ（地下墓地・穴と足場、壊せる壁の奥に秘密）
    private string[] stage4Map = new string[]
    {
        "..............................W.....",
        ".....................R........W.....",
        "...................C..M...O...W..C..",
        ".......C........O.===.........=====.",
        "......===...........................",
        ".....C......===.........====........",
        "..P......Z..........Z..F.....T....G.",
        "############...##^^#####....########"
    };

    // ステージ5のマップ（時計塔・足場を登って壁を越え、玉座で最終決戦）
    private string[] stage5Map = new string[]
    {
        "..............C.....................",
        ".............===.B....R.............",
        "..........C.........#...............",
        ".........===........#...............",
        "....................#...............",
        "....C===....B.......#......C........",
        "..P.....S...........#S.A..F..X..G...",
        "#########^^^########################"
    };

    private int stageNumber = 1;

    // 落下時の復帰地点とステージ幅（他スクリプトから参照）
    public static Vector3 RespawnPoint = new Vector3(2f, 2f, 0f);
    public static int CheckpointStage = -1; // チェックポイント到達済みステージ
    public static Vector3 CheckpointPoint;  // その復帰地点
    public static int StageWidth = 30;

    private void Awake()
    {
        // カメラがStartで参照するため、ステージ幅を先に確定させる
        stageNumber = GameManager.Instance != null ? GameManager.Instance.stageNumber : 1;
        StageWidth = GetMap()[0].Length;
    }

    private void Start() { BuildStage(); }

    // GameManager.stageNumberに応じたマップを生成する
    private void BuildStage()
    {
        stageNumber = GameManager.Instance != null ? GameManager.Instance.stageNumber : 1;
        string[] map = GetMap();
        StageWidth = map[0].Length;
        BuildBackground();
        for (int row = 0; row < map.Length; row++)
        {
            for (int col = 0; col < map[row].Length; col++)
            {
                int x = col;
                int y = map.Length - 1 - row; // 下の行ほどyが小さい
                switch (map[row][col])
                {
                    case '#': CreateGround(x, y); break;
                    case 'P': SpawnPlayer(x, y); break;
                    case 'S': SpawnEnemy<SkeletonEnemy>("Skeleton", x, y, "skeleton_walk", 4, 6f, skeletonSprite); break;
                    case 'B': SpawnEnemy<BatEnemy>("Bat", x, y, "bat_flap", 4, 10f, batSprite, 0f); break;
                    case 'O': SpawnEnemy<GhostEnemy>("Ghost", x, y, "ghost", 2, 3f, null, 0f); break;
                    case 'Z': SpawnEnemy<ZombieEnemy>("Zombie", x, y, "zombie", 2, 3f, null); break;
                    case 'A': SpawnEnemy<ArmorEnemy>("Armor", x, y, "armor", 2, 3f, null); break;
                    case 'M': SpawnEnemy<MedusaEnemy>("Medusa", x, y, "medusa", 2, 5f, null, 0f); break;
                    case 'R': SpawnEnemy<SpiderEnemy>("Spider", x, y, "spider", 2, 4f, null, 0f); break;
                    case 'L': SpawnEnemy<FleamanEnemy>("Fleaman", x, y, "fleaman", 2, 5f, null); break;
                    case '=': CreatePlatform(x, y); break;
                    case '^': CreateSpikes(x, y); break;
                    case 'W': CreateObject("BreakableWall", x, y, FirstSprite("wall_cracked", brickSprite), false, -1f, 0).AddComponent<BreakableWall>(); break;
                    case 'T': CreateObject("TreasureChest", x, y, FirstSprite("chest_closed", null), true, -1f, 0).AddComponent<TreasureChest>(); break;
                    case 'F': CreateObject("Checkpoint", x, y, FirstSprite("flag", null), true, -1f, -3).AddComponent<Checkpoint>(); break;
                    case 'C': SpawnCandle(x, y); break;
                    case 'H': SpawnPickup(x, y, Pickup.Kind.Heart, "heart_big", heartSprite); break;
                    case 'G': SpawnDoor(x, y); break;
                    case 'X': SpawnBoss(x, y); break;
                }
            }
        }
        BuildDecorations(map);
        BuildUnderground(map);
        BuildEdgeWalls(map[0].Length);
    }

    // ステージ番号に応じたマップを返す（GameManagerがなければステージ1）
    private string[] GetMap()
    {
        switch (stageNumber)
        {
            case 2: return stage2Map;
            case 3: return stage3Map;
            case 4: return stage4Map;
            case 5: return stage5Map;
            default: return stage1Map;
        }
    }

    // ステージごとの背景層（屋外→大広間→玉座の間）
    private void BuildBackground()
    {
        GameObject go = new GameObject("ParallaxBackground");
        ParallaxBackground bg = go.AddComponent<ParallaxBackground>();
        if (stageNumber == 1)
        {
            bg.AddLayer("bg_sky", 0.05f, -30, Color.white);
            bg.AddLayer("bg_castle", 0.25f, -25, Color.white);
            bg.AddLayer("bg_fence", 0.55f, -15, Color.white);
        }
        else if (stageNumber == 2)
        {
            bg.AddLayer("bg_sky", 0.05f, -30, new Color(0.35f, 0.38f, 0.5f, 1f));
            bg.AddLayer("bg_pillars", 0.35f, -20, Color.white);
        }
        else if (stageNumber == 3)
        {
            bg.AddLayer("bg_sky", 0.05f, -30, new Color(0.3f, 0.25f, 0.38f, 1f));
            bg.AddLayer("bg_pillars", 0.3f, -20, new Color(0.85f, 0.7f, 0.75f, 1f));
        }
        else if (stageNumber == 4)
        {
            // 地下墓地：暗い緑がかった柱列
            bg.AddLayer("bg_sky", 0.05f, -30, new Color(0.12f, 0.16f, 0.14f, 1f));
            bg.AddLayer("bg_pillars", 0.35f, -20, new Color(0.55f, 0.7f, 0.6f, 1f));
            bg.AddLayer("bg_fence", 0.55f, -15, new Color(0.7f, 0.8f, 0.7f, 1f));
        }
        else
        {
            // 時計塔：紫がかった夜空と城、赤い柱列
            bg.AddLayer("bg_sky", 0.05f, -30, new Color(0.55f, 0.45f, 0.7f, 1f));
            bg.AddLayer("bg_castle", 0.25f, -25, new Color(0.8f, 0.75f, 0.9f, 1f));
            bg.AddLayer("bg_pillars", 0.4f, -20, new Color(0.75f, 0.6f, 0.7f, 1f));
        }
    }

    // 地面タイル（ステージで材質が変わる）
    private void CreateGround(int x, int y)
    {
        string tile = stageNumber == 1 ? "tile_stone_top"
            : stageNumber == 2 || stageNumber == 5 ? "tile_marble"
            : "tile_brick_dark";
        GameObject go = CreateObject("Ground", x, y,
            FirstSprite(tile, groundSprite, brickSprite), false, -1f, -1);
        if (stageNumber == 2)
            go.GetComponent<SpriteRenderer>().color = new Color(0.55f, 0.6f, 0.78f, 1f);
        if (stageNumber == 5)
            go.GetComponent<SpriteRenderer>().color = new Color(0.5f, 0.45f, 0.68f, 1f);
    }

    // 地面の下を装飾タイルで埋める（カメラ下端まで、当たり判定なし）
    // 深くなるほど暗くして立体感を出す
    private void BuildUnderground(string[] map)
    {
        string groundRow = map[map.Length - 1];
        for (int x = 0; x < groundRow.Length; x++)
        {
            // 穴の下は埋めない（床に見えて落下する理不尽を防ぐ）
            if (groundRow[x] != '#' && groundRow[x] != '^') continue;
            for (int y = -1; y >= -5; y--)
            {
                string tile = y == -1 && stageNumber != 3
                    ? "tile_stone" : "tile_brick_dark";
                GameObject go = CreateDecor(x, y, tile, -2);
                if (go != null)
                {
                    float shade = 1f + y * 0.13f; // y=-1で0.87、y=-5で0.35
                    go.GetComponent<SpriteRenderer>().color =
                        new Color(shade, shade, shade * 1.05f, 1f);
                }
            }
        }
    }

    // 背景装飾を一定間隔で並べる（当たり判定なし、奥に描画）
    private void BuildDecorations(string[] map)
    {
        int width = map[0].Length;
        string groundRow = map[map.Length - 1];
        for (int x = 2; x < width; x++)
        {
            // 地面がない列（穴・トゲ）には床置き装飾を置かない
            bool hasGround = x < groundRow.Length && groundRow[x] == '#';
            if (stageNumber == 1)
            {
                // 屋外：火鉢を置く
                if (x % 7 == 2 && hasGround) SpawnTorch(x, 1);
            }
            else
            {
                // 屋内：柱・窓・旗・シャンデリア
                if (x % 8 == 2)
                {
                    if (hasGround) CreateDecor(x, 1, "pillar_base", -6);
                    CreateDecor(x, 2, "pillar_mid", -6);
                    CreateDecor(x, 3, "pillar_mid", -6);
                    CreateDecor(x, 4, "pillar_top", -6);
                }
                if (x % 8 == 6)
                    CreateDecor(x, 3, (x / 8) % 2 == 0 ? "window_lit" : "window_dark", -7);
                if (x % 8 == 4)
                    CreateDecor(x, 4, stageNumber == 2 ? "banner_blue" : "banner_red", -6);
                if (x % 10 == 5)
                {
                    GameObject ch = CreateDecor(x, 5, "chandelier", -5);
                    if (ch != null) ch.transform.position += Vector3.right * 0.5f;
                }
                if ((stageNumber == 3 || stageNumber == 4) && x % 9 == 7 && hasGround)
                    CreateDecor(x, 1, (x / 9) % 2 == 0 ? "statue" : "coffin", -4);
                if (x % 7 == 3 && hasGround) SpawnTorch(x, 1);
            }
        }
    }

    // すり抜け足場（下から跳んで乗れる一方通行）
    private void CreatePlatform(int x, int y)
    {
        GameObject go = CreateObject("Platform", x, y,
            FirstSprite("platform_wood", groundSprite), false, -1f, -1);
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        col.usedByEffector = true;
        PlatformEffector2D effector = go.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 170f;
    }

    // トゲ床（見た目は地面行、判定は少し上まで）
    private void CreateSpikes(int x, int y)
    {
        GameObject go = CreateObject("Spikes", x, y,
            FirstSprite("spikes", null), true, -1f, -1);
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        col.size = new Vector2(0.9f, 1.3f);
        col.offset = new Vector2(0f, 0.25f);
        go.AddComponent<Spikes>();
    }

    // ステージ左右端の見えない壁（落下・ゴール飛び越し防止）
    private void BuildEdgeWalls(int width)
    {
        foreach (int x in new int[] { -1, width })
        {
            GameObject go = new GameObject("StageWall");
            go.transform.position = new Vector3(x, 4f, 0f);
            go.transform.SetParent(transform);
            BoxCollider2D col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(1f, 14f);
        }
    }

    // 装飾1個（スプライトがなければ何もしない）
    private GameObject CreateDecor(int x, int y, string spriteName, int sortingOrder)
    {
        Sprite sprite = AssetFactory.Get(spriteName);
        if (sprite == null) return null;
        GameObject go = new GameObject("Decor_" + spriteName);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.SetParent(transform);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = sortingOrder;
        return go;
    }

    // 炎が揺れる火鉢
    private void SpawnTorch(int x, int y)
    {
        GameObject go = CreateDecor(x, y, "torch_0", -4);
        if (go == null) return;
        SpriteAnimator animator = go.AddComponent<SpriteAnimator>();
        animator.Play(AssetFactory.Frames("torch", 2), 6f);
    }

    // 敵を生成してアニメーションを付ける
    private void SpawnEnemy<T>(string name, int x, int y, string framePrefix,
        int frameCount, float fps, Sprite fallback, float gravity = 1f) where T : Enemy
    {
        Sprite[] frames = AssetFactory.Frames(framePrefix, frameCount);
        Sprite first = frames.Length > 0 && frames[0] != null ? frames[0] : fallback;
        // 飛行敵はトリガー化して壁・地面・敵と物理的にぶつからない
        bool flying = name == "Bat" || name == "Ghost"
            || name == "Medusa" || name == "Spider";
        GameObject go = CreateObject(name, x, y, first, flying, gravity, 1);
        go.AddComponent<T>();
        if (frames.Length > 0 && frames[0] != null)
        {
            SpriteAnimator animator = go.AddComponent<SpriteAnimator>();
            animator.Play(frames, fps);
        }
    }

    // キャンドル（炎アニメーション付き）
    private void SpawnCandle(int x, int y)
    {
        Sprite[] frames = AssetFactory.Frames("candle", 2);
        Sprite first = frames[0] != null ? frames[0] : candleSprite;
        GameObject go = CreateObject("Candle", x, y, first, true, -1f, 0);
        go.AddComponent<Candle>();
        if (frames[0] != null)
        {
            SpriteAnimator animator = go.AddComponent<SpriteAnimator>();
            animator.Play(frames, 5f);
        }
    }

    // ゴール扉
    private void SpawnDoor(int x, int y)
    {
        GameObject go = CreateObject("GoalDoor", x, y,
            FirstSprite("door_closed", doorSprite), true, -1f, 0);
        BoxCollider2D col = go.GetComponent<BoxCollider2D>();
        col.size = new Vector2(1.2f, 2f);
        col.offset = new Vector2(0f, 0.4f);
        go.AddComponent<GoalDoor>();
    }

    // ボス（待機アニメーション付き。ジャンプ中はBossEnemyが差し替える）
    private void SpawnBoss(int x, int y)
    {
        Sprite[] frames = AssetFactory.Frames("boss_idle", 2);
        Sprite first = frames[0] != null ? frames[0] : bossSprite;
        GameObject go = CreateObject("Boss", x, y, first, false, 1f, 1);
        // スプライト2ユニットに合わせた判定（足元は地面上面に一致）
        BoxCollider2D bossCol = go.GetComponent<BoxCollider2D>();
        bossCol.size = new Vector2(1.2f, 1.9f);
        bossCol.offset = new Vector2(0f, 0.45f);
        Rigidbody2D bossRb = go.GetComponent<Rigidbody2D>();
        if (bossRb != null) bossRb.mass = 10f; // プレイヤーに押されない
        go.AddComponent<BossEnemy>();
        if (frames[0] != null)
        {
            SpriteAnimator animator = go.AddComponent<SpriteAnimator>();
            animator.Play(frames, 2f);
        }
    }

    // アイテム配置
    private void SpawnPickup(int x, int y, Pickup.Kind kind,
        string spriteName, Sprite fallback)
    {
        GameObject go = CreateObject("Pickup", x, y,
            FirstSprite(spriteName, fallback), true, -1f, 1);
        Pickup pickup = go.AddComponent<Pickup>();
        pickup.kind = kind;
    }

    // アセットパック優先、なければInspector設定を使う
    private static Sprite FirstSprite(string assetName, params Sprite[] fallbacks)
    {
        Sprite sprite = AssetFactory.Get(assetName);
        if (sprite != null) return sprite;
        if (fallbacks == null) return null;
        foreach (Sprite fallback in fallbacks)
            if (fallback != null) return fallback;
        return null;
    }

    // SpriteRenderer＋BoxCollider2D付きのオブジェクトを作る（gravityが0以上ならRigidbody2Dも付ける）
    private GameObject CreateObject(string name, int x, int y, Sprite sprite,
        bool isTrigger, float gravity, int sortingOrder)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.SetParent(transform);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : MakePlaceholder(ColorFor(name));
        sr.sortingOrder = sortingOrder;
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = isTrigger;
        if (gravity >= 0f) { Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = gravity; rb.freezeRotation = true; rb.interpolation = RigidbodyInterpolation2D.Interpolate; }
        return go;
    }

    // 名前ごとのプレースホルダ色（スプライト未設定時に見えるようにする）
    private static Color ColorFor(string name)
    {
        switch (name)
        {
            case "Ground": return new Color(0.45f, 0.3f, 0.15f);
            case "Skeleton": return Color.white;
            case "Bat": return new Color(0.6f, 0.4f, 0.9f);
            case "Ghost": return new Color(0.85f, 0.9f, 1f);
            case "Zombie": return new Color(0.4f, 0.6f, 0.35f);
            case "Armor": return new Color(0.6f, 0.65f, 0.75f);
            case "Medusa": return new Color(0.35f, 0.7f, 0.4f);
            case "Candle": return new Color(1f, 0.8f, 0.2f);
            case "GoalDoor": return new Color(0.2f, 0.8f, 0.4f);
            case "Boss": return new Color(0.8f, 0.1f, 0.1f);
            case "Pickup": return new Color(1f, 0.2f, 0.4f);
            case "Spider": return new Color(0.35f, 0.2f, 0.5f);
            case "Fleaman": return new Color(0.4f, 0.75f, 0.35f);
            default: return Color.gray;
        }
    }

    // 16x16の単色スプライトを生成する
    private static Sprite MakePlaceholder(Color color)
    {
        Texture2D tex = new Texture2D(16, 16);
        Color[] pixels = new Color[16 * 16];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        tex.SetPixels(pixels);
        tex.Apply();
        tex.filterMode = FilterMode.Point;
        return Sprite.Create(tex, new Rect(0, 0, 16, 16), new Vector2(0.5f, 0.5f), 16f);
    }

    // プレイヤーを生成する（プレハブがあればそれを使い、なければ新規作成する）
    private void SpawnPlayer(int x, int y)
    {
        Vector3 pos = new Vector3(x, y, 0f);
        // 同じステージでチェックポイント到達済みならそこから再開する
        if (CheckpointStage == stageNumber)
        {
            pos = CheckpointPoint;
            RespawnPoint = CheckpointPoint;
        }
        else
        {
            RespawnPoint = pos + Vector3.up * 0.5f;
        }
        if (playerPrefab != null) { GameObject go = Instantiate(playerPrefab, pos, Quaternion.identity); go.tag = "Player"; return; }
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = pos;
        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        Sprite idle = AssetFactory.Get("player_idle");
        sr.sprite = idle != null ? idle
            : playerSprite != null ? playerSprite : MakePlaceholder(Color.red);
        sr.sortingOrder = 2;
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        player.AddComponent<BoxCollider2D>();
        player.AddComponent<PlayerController>();
    }
}
