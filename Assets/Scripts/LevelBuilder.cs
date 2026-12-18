using UnityEngine;

// 文字列マップからステージを組み立てる（'#'地面、'P'プレイヤー、'S'スケルトン、'B'バット、'C'キャンドル、'G'ゴール、'X'ボス）
public class LevelBuilder : MonoBehaviour
{
    public Sprite groundSprite, brickSprite; // 地面・予備の地面
    public Sprite playerSprite, skeletonSprite, batSprite; // プレイヤー・スケルトン・バット
    public Sprite candleSprite, doorSprite, bossSprite, heartSprite; // キャンドル・ゴール扉・ボス・ハート
    public GameObject playerPrefab; // プレイヤーのプレハブ（未設定可）

    // ステージ1のマップ
    public string[] stage1Map = new string[]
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

    // ステージ2のマップ
    public string[] stage2Map = new string[]
    {
        "..............................",
        "..............................",
        ".........B....................",
        "..........................B...",
        "......C.............C.........",
        "....S.......S......S.....G....",
        "..........P...................",
        "##############################"
    };

    // ステージ3のマップ（ボスあり）
    public string[] stage3Map = new string[]
    {
        "..............................",
        "..............................",
        "..............................",
        ".........B....................",
        "......C.............C.........",
        "....S.......S............G....",
        "..........P...........X.......",
        "##############################"
    };

    private void Start() { BuildStage(); }

    // GameManager.stageNumberに応じたマップを生成する
    private void BuildStage()
    {
        string[] map = GetMap();
        for (int row = 0; row < map.Length; row++)
        {
            for (int col = 0; col < map[row].Length; col++)
            {
                int x = col;
                int y = map.Length - 1 - row; // 下の行ほどyが小さい
                switch (map[row][col])
                {
                    case '#': CreateObject("Ground", x, y, groundSprite != null ? groundSprite : brickSprite, false, -1f); break;
                    case 'P': SpawnPlayer(x, y); break;
                    case 'S': GameObject skeleton = CreateObject("Skeleton", x, y, skeletonSprite, false, 1f); skeleton.AddComponent<SkeletonEnemy>(); break;
                    case 'B': GameObject bat = CreateObject("Bat", x, y, batSprite, false, 0f); bat.AddComponent<BatEnemy>(); break;
                    case 'C': CreateObject("Candle", x, y, candleSprite, false, -1f).AddComponent<Candle>(); break;
                    case 'H': GameObject heart = CreateObject("Heart", x, y, heartSprite, true, -1f); heart.AddComponent<Pickup>(); break;
                    case 'G': CreateObject("GoalDoor", x, y, doorSprite, true, -1f).AddComponent<GoalDoor>(); break;
                    case 'X': GameObject boss = CreateObject("Boss", x, y, bossSprite, false, 1f); boss.AddComponent<BossEnemy>(); break;
                }
            }
        }
    }

    // ステージ番号に応じたマップを返す（GameManagerがなければステージ1）
    private string[] GetMap() { int n = GameManager.Instance != null ? GameManager.Instance.stageNumber : 1; return n == 2 ? stage2Map : n == 3 ? stage3Map : stage1Map; }

    // SpriteRenderer＋BoxCollider2D付きのオブジェクトを作る（gravityが0以上ならRigidbody2Dも付ける）
    private GameObject CreateObject(string name, int x, int y, Sprite sprite, bool isTrigger, float gravity)
    {
        GameObject go = new GameObject(name);
        go.transform.position = new Vector3(x, y, 0f);
        go.transform.SetParent(transform);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite != null ? sprite : MakePlaceholder(ColorFor(name));
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.isTrigger = isTrigger;
        if (gravity >= 0f) { Rigidbody2D rb = go.AddComponent<Rigidbody2D>(); rb.gravityScale = gravity; rb.freezeRotation = true; }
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
            case "Candle": return new Color(1f, 0.8f, 0.2f);
            case "GoalDoor": return new Color(0.2f, 0.8f, 0.4f);
            case "Boss": return new Color(0.8f, 0.1f, 0.1f);
            case "Heart": return new Color(1f, 0.2f, 0.4f);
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
        if (playerPrefab != null) { GameObject go = Instantiate(playerPrefab, pos, Quaternion.identity); go.tag = "Player"; return; }
        GameObject player = new GameObject("Player");
        player.tag = "Player";
        player.transform.position = pos;
        SpriteRenderer sr = player.AddComponent<SpriteRenderer>();
        sr.sprite = playerSprite != null ? playerSprite : MakePlaceholder(Color.red);
        Rigidbody2D rb = player.AddComponent<Rigidbody2D>();
        rb.freezeRotation = true;
        player.AddComponent<BoxCollider2D>();
        player.AddComponent<PlayerController>();
    }
}
