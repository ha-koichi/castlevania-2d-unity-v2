# 悪魔城風 2Dアクションゲーム（Unity 2022.3 LTS）

## v2 修正点（2026-11-08、Unity未検証・ファイル確認のみ）

- `Assets/Sprites/` のPNG 9枚に `.meta` を追加し、`Main.unity` のLevelBuilderに全スプライトを割り当て済み。開いてすぐドット絵で表示されます（手動のドラッグ不要）。
- `Main.unity` に `HUD Canvas`（HUDManager付き）を追加。HUDManagerは未設定の項目をPlay時に自動生成するため、スコア・タイマー・ステージ名・HPバー・メッセージが表示されます。
- ジャンプと鞭が効かない不具合を修正：`PlayerController` の地面・敵レイヤー既定値が0（何も検出しない）だったため、地面=Default(1)・敵=全レイヤー(-1)にし、地面判定で自分のコライダーを除外しました。`SkeletonEnemy` の地面レイヤーも同様に修正（0のままだとその場で震えるだけでした）。
- ステージクリア後に次ステージへ進むようにしました：クリア表示の2.5秒後にステージ番号を進めて再読み込みします（ステージ3クリア時はそのまま終了）。
- 上記はこの環境にUnityがないためエディタでの動作確認はしていません。開いたらConsoleを確認してください。問題があれば元のzip（v1）がそのまま残っています。

悪魔城ドラキュラのようなステージクリア型 2D アクションゲームの Unity プロジェクトです。
横スクロールで進み、鞭で敵を倒し、キャンドルを壊してアイテムを回収し、ゴール扉にたどり着くとステージクリアです。

## 必要なもの

- Unity Hub
- Unity エディタ **2022.3 LTS（2022.3.20f1 推奨）**
- 対応するプラットフォームモジュール（Windows / Mac など遊びたい環境のもの）

## 開き方（Unity Hub）

1. Unity Hub を起動します。
2. 右上の [Open]（または [Add]）を押し、このフォルダ（`castlevania-2d-unity`）を選びます。
3. エディタのバージョンを聞かれたら **2022.3.20f1**（2022.3 LTS）を選びます。
   - 入っていない場合は Unity Hub の [Installs] から 2022.3 LTS をインストールしてください。
4. 初回はパッケージの解決やアセットのインポートに数分かかります。完了するまで待ちます。

## シーンを開いて遊ぶ

1. Project ウィンドウで `Assets/Scenes/Main.unity` をダブルクリックして開きます。
2. 上部の ▶（Play）ボタンを押します。
3. ゲームが始まります。■ を押すと停止します。

## 操作

| キー | 動作 |
| --- | --- |
| ← / →（または A / D） | 左右に移動 |
| Space | ジャンプ |
| X | 鞭で攻撃 |
| R | リスタート（ゲームオーバー時・ステージ最初から） |

## ステージの組み立て（LevelBuilder）

- ステージは `LevelBuilder` の文字列マップから生成されます。
- マップの文字の意味は以下の通りです。

| 文字 | 意味 |
| --- | --- |
| `#` | 地面（タイル） |
| `P` | プレイヤーの出現位置 |
| `S` | スケルトン |
| `B` | バット |
| `C` | キャンドル（壊すとアイテム） |
| `G` | ゴール扉 |
| `H` | ハート（回復アイテム） |

- `LevelBuilder` の Inspector で、地面・敵・キャンドル・ゴールなど各スプライト（`Assets/Sprites/` 内の PNG）を割り当てます。スプライトは Resources.Load ではなく Inspector 設定です。
- プレイヤー・敵などの Prefab は `Assets/Prefabs/` に置く想定です。

## StageSetup の使い方（空シーンから作る場合）

`Main.unity` を使わず、空のシーンから組み立て直したい場合の手順です。

1. Unity エディタで新しいシーンを作ります（`File > New Scene`）。
2. メニューから **[Tools] > [Castlevania-like] > [Setup Stage 1]** を選びます。
3. 以下のオブジェクトが自動生成されます。
   - `Main Camera`（`CameraFollow` 付き、Orthographic）
   - `GameManager`
   - `LevelBuilder`
   - `HUD Canvas`（HPバー・スコア・タイマー・ステージ名の表示枠付き、`HUDManager` 付き）
4. その後、Inspector で以下を設定します。
   - `LevelBuilder`：各スプライト、文字列マップ、プレイヤー Prefab など
   - `HUD Canvas` の `HUDManager`：HPバー（Image）、スコア・タイマー・ステージ名（Text）への参照
   - `GameManager`：ステージ設定、プレイヤー参照など
5. シーンを保存して（`File > Save`）、Play します。

## フォルダ構成

```
castlevania-2d-unity/
├── README_JA.md
├── Packages/
│   └── manifest.json        # 2D標準パッケージのみ
├── ProjectSettings/
│   ├── ProjectVersion.txt   # 2022.3.20f1
│   └── ProjectSettings.asset
└── Assets/
    ├── Scenes/
    │   └── Main.unity       # 最小構成のシーン（カメラ＋空の管理オブジェクト）
    ├── Scripts/             # ゲームロジック（Player/Enemy/GameManager 等）
    ├── Editor/
    │   └── StageSetup.cs    # Tools メニューからステージ土台を生成
    ├── Sprites/             # PIL生成のドット絵 PNG（32x32、ボスは64x64）
    └── Prefabs/             # プレイヤー・敵などの Prefab 置き場
```

## 注意点

- **この環境では Unity エディタでの動作確認はしていません。** 初回起動時に Console ウィンドウを確認し、エラーが出た場合は表示内容に沿って対応してください。
- `Assets/Scripts/` のスクリプトが揃っていない状態で Play すると、参照切れ（Missing Script）やコンパイルエラーになります。スクリプト類がすべて配置されていることを確認してから Play してください。
- `Main.unity` は GameManager / LevelBuilder / CameraFollow が付いた状態で保存してあります。スプライトを Inspector で割り当てていない場合、地面・敵などは色付きの四角（プレースホルダ）で表示されます。`Assets/Sprites/` の PNG を LevelBuilder に割り当てるとドット絵になります。
- `StageSetup.cs` は `GameManager` / `LevelBuilder` / `HUDManager` / `CameraFollow` が存在する前提でコンパイルされます。スクリプトが未配置の状態でメニューを実行するとエラーになります。
- スプライトの Import 設定は、Unity 側の既定（Sprite 2D）で取り込まれます。ドット絵をくっきり表示したい場合は、各 PNG の Inspector で Filter Mode を `Point (no filter)`、Compression を `None` にするとにじみません。
- Pixels Per Unit は用途に合わせて調整してください（例：32）。
- 敵・ボスの挙動、HP・スコアの数値などは各スクリプト内の定数・Inspector 値で調整できます。
