using UnityEngine;

// 実績システム：解除状態とカウンタをPlayerPrefsに保存する
public static class Achievements
{
    public struct Def
    {
        public string id;
        public string title;
        public string desc;
        public Def(string id, string title, string desc)
        {
            this.id = id; this.title = title; this.desc = desc;
        }
    }

    public static readonly Def[] All = new Def[]
    {
        new Def("first_clear", "城門突破", "ステージ1をクリアする"),
        new Def("boss_down", "城主討伐", "月下の城主を倒す"),
        new Def("all_clear", "月下の城制覇", "全5ステージをクリアする"),
        new Def("no_damage", "無傷の狩人", "ダメージを受けずにステージをクリアする"),
        new Def("kills_100", "百人斬り", "敵を累計100体倒す"),
        new Def("kills_500", "五百人斬り", "敵を累計500体倒す"),
        new Def("candles_50", "燭台破壊者", "キャンドルを累計50個壊す"),
        new Def("chest", "宝探し", "宝箱を開ける"),
        new Def("wall", "隠し部屋", "壊せる壁を壊す"),
        new Def("score_10000", "一万点", "スコア10000点に到達する"),
        new Def("hard_clear", "真の狩人", "難易度HARDで全ステージをクリアする"),
        new Def("loop2_clear", "終わらない夜", "2周目をクリアする"),
    };

    public static bool IsUnlocked(string id)
    {
        return PlayerPrefs.GetInt("ach_" + id, 0) == 1;
    }

    public static int UnlockedCount
    {
        get
        {
            int count = 0;
            foreach (Def def in All)
                if (IsUnlocked(def.id)) count++;
            return count;
        }
    }

    // 実績を解除する（初回だけ通知）
    public static void Unlock(string id)
    {
        if (IsUnlocked(id)) return;
        PlayerPrefs.SetInt("ach_" + id, 1);
        PlayerPrefs.Save();
        string title = id;
        foreach (Def def in All)
            if (def.id == id) title = def.title;
        SoundManager.Play("select");
        JuiceEffects.Flash(new Color(1f, 0.85f, 0.3f, 0.3f), 0.4f);
        if (GameManager.Instance != null)
            GameManager.Instance.ShowMessage("実績解除「" + title + "」", 3f);
    }

    // カウンタを増やし、閾値で実績を解除する
    public static void Increment(string counterKey, int threshold, string achievementId)
    {
        int value = PlayerPrefs.GetInt("cnt_" + counterKey, 0) + 1;
        PlayerPrefs.SetInt("cnt_" + counterKey, value);
        PlayerPrefs.Save();
        if (value >= threshold) Unlock(achievementId);
    }

    // 敵撃破カウンタ（100体と500体の両方を判定）
    public static void IncrementKills()
    {
        int value = PlayerPrefs.GetInt("cnt_kills", 0) + 1;
        PlayerPrefs.SetInt("cnt_kills", value);
        PlayerPrefs.Save();
        if (value >= 100) Unlock("kills_100");
        if (value >= 500) Unlock("kills_500");
    }

    // タイトル画面用の一覧テキスト
    public static string ListText()
    {
        string text = "実績 " + UnlockedCount + " / " + All.Length + "\n";
        foreach (Def def in All)
        {
            text += (IsUnlocked(def.id) ? "★ " : "☆ ")
                + def.title + " … " + def.desc + "\n";
        }
        return text.TrimEnd();
    }
}
