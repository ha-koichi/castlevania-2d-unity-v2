using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// 外部音源なしで効果音・BGM・ジングルを手続き生成するサウンドマネージャー。
//
// 使い方:
//   SoundManager.Play("whip");        // 効果音
//   SoundManager.PlayBgm(1);          // ステージBGM（ループ）
//   SoundManager.PlayBossBgm();       // ボス戦BGM（ループ）
//   SoundManager.StopBgm();           // BGM停止（フェードアウト）
//   SoundManager.PlayJingle("clear"); // ジングル（再生中はBGMが小さくなる）
//
// 初回呼び出し時にDontDestroyOnLoadのシングルトンを自動生成するので、
// シーンへ手作業で配置する必要はない。クリップは初回再生時に生成して
// キャッシュするため、2回目以降は生成コストがかからない。
public class SoundManager : MonoBehaviour
{
    private const int SampleRate = 44100;
    private const int SfxPoolSize = 12;
    // ボス戦BGMの管理キー（ステージ番号1〜3と衝突しない値）
    private const int BossBgmKey = 99;

    private static SoundManager instance;

    private readonly List<AudioSource> sfxPool = new List<AudioSource>();
    private readonly Dictionary<string, AudioClip> clipCache =
        new Dictionary<string, AudioClip>();
    private readonly Dictionary<int, AudioClip> bgmCache =
        new Dictionary<int, AudioClip>();

    private AudioSource bgmSource;
    private AudioSource jingleSource;
    private int nextSfxIndex;
    private int currentBgmStage = -1;
    private float bgmVolume = 0.25f;
    private float sfxVolume = 0.8f;
    private Coroutine bgmFadeCoroutine;
    private Coroutine jingleDuckCoroutine;

    // ------------------------------------------------------------------
    // 公開API
    // ------------------------------------------------------------------

    // 効果音を再生する。
    // name: whip / hit / jump / hurt / pickup / explosion / throw /
    //       flame / select / boss_roar / teleport / slam / warn / shockwave
    public static void Play(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        EnsureInstance();
        AudioClip clip = instance.GetSfxClip(name);
        if (clip == null)
        {
            Debug.LogWarning("SoundManager: 未知の効果音名です: " + name);
            return;
        }

        AudioSource source = instance.GetFreeSfxSource();
        source.volume = instance.sfxVolume;
        source.PlayOneShot(clip);
    }

    // ステージBGMをループ再生する。stageは1〜3を想定し、
    // ステージごとに移調とテンポが少し変わる。
    // 同じステージのBGMが再生中なら何もしない（シーン再読み込み対策）。
    public static void PlayBgm(int stage)
    {
        EnsureInstance();
        int normalizedStage = NormalizeStage(stage);
        if (instance.currentBgmStage == normalizedStage
            && instance.bgmSource.isPlaying)
        {
            return;
        }

        instance.currentBgmStage = normalizedStage;
        instance.StartBgmFade(instance.GetBgmClip(normalizedStage));
    }

    // ボス戦BGMをループ再生する。ステージBGMとは別キーで管理し、
    // PlayBgmを呼ぶと通常BGMへ戻る。再生中なら何もしない。
    public static void PlayBossBgm()
    {
        EnsureInstance();
        if (instance.currentBgmStage == BossBgmKey
            && instance.bgmSource.isPlaying)
        {
            return;
        }

        instance.currentBgmStage = BossBgmKey;
        instance.StartBgmFade(instance.GetBossBgmClip());
    }

    // BGMをフェードアウトして止める。
    public static void StopBgm()
    {
        if (instance == null) return;
        instance.currentBgmStage = -1;
        if (instance.bgmFadeCoroutine != null)
            instance.StopCoroutine(instance.bgmFadeCoroutine);
        instance.bgmFadeCoroutine =
            instance.StartCoroutine(instance.FadeOutBgm(0.5f));
    }

    // ジングルを再生する。name: clear / gameover / ending
    // 再生中はBGMの音量を下げ、終わったら戻す。
    public static void PlayJingle(string name)
    {
        if (string.IsNullOrEmpty(name)) return;
        EnsureInstance();
        AudioClip clip = instance.GetJingleClip(name);
        if (clip == null)
        {
            Debug.LogWarning("SoundManager: 未知のジングル名です: " + name);
            return;
        }

        instance.jingleSource.Stop();
        instance.jingleSource.clip = clip;
        instance.jingleSource.volume = 0.55f;
        instance.jingleSource.Play();

        if (instance.jingleDuckCoroutine != null)
            instance.StopCoroutine(instance.jingleDuckCoroutine);
        instance.jingleDuckCoroutine =
            instance.StartCoroutine(instance.DuckBgm(clip.length));
    }

    // よく使うクリップを先に生成しておく（タイトル画面やロード中向け）。
    // 呼ばなくても初回再生時に遅延生成される。
    public static void Prewarm(int stage = 1)
    {
        EnsureInstance();
        string[] names =
        {
            "whip", "hit", "jump", "hurt", "pickup",
            "explosion", "throw", "flame", "select", "boss_roar",
            "teleport", "slam", "warn", "shockwave"
        };
        foreach (string name in names) instance.GetSfxClip(name);
        instance.GetBgmClip(NormalizeStage(stage));
    }

    // BGM音量（0〜1、既定0.25）
    public static void SetBgmVolume(float volume)
    {
        EnsureInstance();
        instance.bgmVolume = Mathf.Clamp01(volume);
        if (instance.jingleDuckCoroutine == null)
            instance.bgmSource.volume = instance.bgmVolume;
    }

    // 効果音音量（0〜1、既定0.8）
    public static void SetSfxVolume(float volume)
    {
        EnsureInstance();
        instance.sfxVolume = Mathf.Clamp01(volume);
    }

    // ------------------------------------------------------------------
    // シングルトンとAudioSourceプール
    // ------------------------------------------------------------------

    private static void EnsureInstance()
    {
        if (instance != null) return;
        GameObject go = new GameObject("SoundManager");
        instance = go.AddComponent<SoundManager>();
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
        DontDestroyOnLoad(gameObject);

        for (int i = 0; i < SfxPoolSize; i++)
        {
            AudioSource source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            sfxPool.Add(source);
        }

        bgmSource = gameObject.AddComponent<AudioSource>();
        bgmSource.playOnAwake = false;
        bgmSource.loop = true;
        bgmSource.volume = bgmVolume;

        jingleSource = gameObject.AddComponent<AudioSource>();
        jingleSource.playOnAwake = false;
        jingleSource.loop = false;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private AudioSource GetFreeSfxSource()
    {
        // 空いているソースを優先し、全部埋まっていたら順番に上書きする
        for (int i = 0; i < sfxPool.Count; i++)
        {
            int index = (nextSfxIndex + i) % sfxPool.Count;
            if (!sfxPool[index].isPlaying)
            {
                nextSfxIndex = (index + 1) % sfxPool.Count;
                return sfxPool[index];
            }
        }
        AudioSource source = sfxPool[nextSfxIndex];
        nextSfxIndex = (nextSfxIndex + 1) % sfxPool.Count;
        return source;
    }

    private static int NormalizeStage(int stage)
    {
        if (stage < 1) return 1;
        return ((stage - 1) % 3) + 1;
    }

    // ------------------------------------------------------------------
    // BGMフェードとジングル時のダッキング
    // ------------------------------------------------------------------

    private void StartBgmFade(AudioClip clip)
    {
        if (bgmFadeCoroutine != null) StopCoroutine(bgmFadeCoroutine);
        bgmFadeCoroutine = StartCoroutine(CrossfadeBgm(clip));
    }

    private IEnumerator CrossfadeBgm(AudioClip clip)
    {
        if (bgmSource.isPlaying)
        {
            float startVolume = bgmSource.volume;
            float elapsed = 0f;
            while (elapsed < 0.35f)
            {
                elapsed += Time.unscaledDeltaTime;
                bgmSource.volume =
                    Mathf.Lerp(startVolume, 0f, elapsed / 0.35f);
                yield return null;
            }
            bgmSource.Stop();
        }

        bgmSource.clip = clip;
        bgmSource.volume = 0f;
        bgmSource.Play();

        float fadeElapsed = 0f;
        while (fadeElapsed < 0.5f)
        {
            fadeElapsed += Time.unscaledDeltaTime;
            bgmSource.volume =
                Mathf.Lerp(0f, bgmVolume, fadeElapsed / 0.5f);
            yield return null;
        }
        bgmSource.volume = bgmVolume;
        bgmFadeCoroutine = null;
    }

    private IEnumerator FadeOutBgm(float duration)
    {
        float startVolume = bgmSource.volume;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.unscaledDeltaTime;
            bgmSource.volume =
                Mathf.Lerp(startVolume, 0f, elapsed / duration);
            yield return null;
        }
        bgmSource.Stop();
        bgmSource.volume = bgmVolume;
        bgmFadeCoroutine = null;
    }

    private IEnumerator DuckBgm(float duration)
    {
        float duckedVolume = bgmVolume * 0.25f;
        if (bgmSource.isPlaying) bgmSource.volume = duckedVolume;
        yield return new WaitForSecondsRealtime(duration);
        if (bgmSource.isPlaying) bgmSource.volume = bgmVolume;
        jingleDuckCoroutine = null;
    }

    // ------------------------------------------------------------------
    // クリップのキャッシュと生成ディスパッチ
    // ------------------------------------------------------------------

    private AudioClip GetSfxClip(string name)
    {
        AudioClip clip;
        if (clipCache.TryGetValue(name, out clip)) return clip;

        float[] samples;
        switch (name)
        {
            case "whip": samples = MakeWhip(); break;
            case "hit": samples = MakeHit(); break;
            case "jump": samples = MakeJump(); break;
            case "hurt": samples = MakeHurt(); break;
            case "pickup": samples = MakePickup(); break;
            case "explosion": samples = MakeExplosion(); break;
            case "throw": samples = MakeThrow(); break;
            case "flame": samples = MakeFlame(); break;
            case "select": samples = MakeSelect(); break;
            case "boss_roar": samples = MakeBossRoar(); break;
            case "teleport": samples = MakeTeleport(); break;
            case "slam": samples = MakeSlam(); break;
            case "warn": samples = MakeWarn(); break;
            case "shockwave": samples = MakeShockwave(); break;
            default: return null;
        }

        clip = MakeClip("sfx_" + name, samples);
        clipCache[name] = clip;
        return clip;
    }

    private AudioClip GetJingleClip(string name)
    {
        string key = "jingle_" + name;
        AudioClip clip;
        if (clipCache.TryGetValue(key, out clip)) return clip;

        float[] samples;
        switch (name)
        {
            case "clear": samples = MakeClearJingle(); break;
            case "gameover": samples = MakeGameOverJingle(); break;
            case "ending": samples = MakeEndingJingle(); break;
            default: return null;
        }

        clip = MakeClip(key, samples);
        clipCache[key] = clip;
        return clip;
    }

    private AudioClip GetBgmClip(int stage)
    {
        AudioClip clip;
        if (bgmCache.TryGetValue(stage, out clip)) return clip;
        clip = MakeClip("bgm_stage" + stage, MakeBgm(stage));
        bgmCache[stage] = clip;
        return clip;
    }

    private AudioClip GetBossBgmClip()
    {
        AudioClip clip;
        if (bgmCache.TryGetValue(BossBgmKey, out clip)) return clip;
        clip = MakeClip("bgm_boss", MakeBossBgm());
        bgmCache[BossBgmKey] = clip;
        return clip;
    }

    private static AudioClip MakeClip(string name, float[] samples)
    {
        AudioClip clip = AudioClip.Create(
            name, samples.Length, 1, SampleRate, false);
        clip.SetData(samples, 0);
        clip.hideFlags = HideFlags.DontUnloadUnusedAsset;
        return clip;
    }

    // ------------------------------------------------------------------
    // 波形生成の共通部品
    // ------------------------------------------------------------------

    private enum Wave
    {
        Sine,
        Square,
        Triangle,
        Saw
    }

    private static float[] NewBuffer(float seconds)
    {
        return new float[Mathf.Max(1, Mathf.RoundToInt(seconds * SampleRate))];
    }

    private static float MidiToFrequency(float midi)
    {
        return 440f * Mathf.Pow(2f, (midi - 69f) / 12f);
    }

    // 音をバッファへ加算する。周波数は開始値から終了値へ直線変化する。
    private static void AddTone(
        float[] buffer, float startSeconds, float durationSeconds,
        float frequencyStart, float frequencyEnd, Wave wave,
        float amplitude, float decayPower = 1.5f)
    {
        int start = Mathf.RoundToInt(startSeconds * SampleRate);
        int count = Mathf.RoundToInt(durationSeconds * SampleRate);
        float phase = 0f;
        for (int i = 0; i < count; i++)
        {
            int index = start + i;
            if (index < 0 || index >= buffer.Length) continue;
            float rate = count <= 1 ? 1f : (float)i / (count - 1);
            float frequency = Mathf.Lerp(frequencyStart, frequencyEnd, rate);
            phase += frequency / SampleRate;

            float value;
            switch (wave)
            {
                case Wave.Square:
                    // 角を少し丸めた矩形波（チップチューンらしい音）
                    value = Mathf.Tanh(2.2f * Mathf.Sin(phase * Mathf.PI * 2f));
                    break;
                case Wave.Triangle:
                    value = 2f * Mathf.Abs(
                        2f * (phase - Mathf.Floor(phase + 0.5f))) - 1f;
                    break;
                case Wave.Saw:
                    value = 2f * (phase - Mathf.Floor(phase + 0.5f));
                    break;
                default:
                    value = Mathf.Sin(phase * Mathf.PI * 2f);
                    break;
            }

            // クリックノイズ防止のアタックと、自然な減衰
            float attack = Mathf.Min(1f, i / (0.004f * SampleRate));
            float envelope = attack * Mathf.Pow(1f - rate, decayPower);
            buffer[index] += value * amplitude * envelope;
        }
    }

    private static void AddNote(
        float[] buffer, float startSeconds, float durationSeconds,
        float midi, Wave wave, float amplitude, float decayPower = 1.2f)
    {
        float frequency = MidiToFrequency(midi);
        AddTone(buffer, startSeconds, durationSeconds,
            frequency, frequency, wave, amplitude, decayPower);
    }

    // ローパスフィルタ付きノイズを加算する（爆発・炎・ハット等）
    private static void AddNoise(
        float[] buffer, float startSeconds, float durationSeconds,
        float amplitude, float cutoffStart, float cutoffEnd,
        int seed, float decayPower = 1.5f)
    {
        int start = Mathf.RoundToInt(startSeconds * SampleRate);
        int count = Mathf.RoundToInt(durationSeconds * SampleRate);
        System.Random random = new System.Random(seed);
        float lowPassed = 0f;
        for (int i = 0; i < count; i++)
        {
            int index = start + i;
            if (index < 0 || index >= buffer.Length) continue;
            float rate = count <= 1 ? 1f : (float)i / (count - 1);
            float cutoff = Mathf.Lerp(cutoffStart, cutoffEnd, rate);
            float coefficient = Mathf.Clamp01(
                2f * Mathf.PI * cutoff / SampleRate);
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            lowPassed += coefficient * (white - lowPassed);
            float attack = Mathf.Min(1f, i / (0.003f * SampleRate));
            float envelope = attack * Mathf.Pow(1f - rate, decayPower);
            buffer[index] += lowPassed * amplitude * envelope;
        }
    }

    // ピークを指定値へそろえ、はみ出しを防ぐ
    private static float[] Normalize(float[] buffer, float peak)
    {
        float max = 0f;
        foreach (float sample in buffer)
            max = Mathf.Max(max, Mathf.Abs(sample));
        if (max <= 0.0001f) return buffer;
        float scale = peak / max;
        for (int i = 0; i < buffer.Length; i++)
            buffer[i] = Mathf.Clamp(buffer[i] * scale, -1f, 1f);
        return buffer;
    }

    // ------------------------------------------------------------------
    // 効果音
    // ------------------------------------------------------------------

    // 鞭の風切り：帯域を掃引するノイズ
    private static float[] MakeWhip()
    {
        float[] buffer = NewBuffer(0.18f);
        System.Random random = new System.Random(101);
        float fast = 0f;
        float slow = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float rate = (float)i / buffer.Length;
            // カットオフを上げてから下げ、風が抜ける感じにする
            float cutoff = Mathf.Lerp(500f, 5200f,
                Mathf.Sin(rate * Mathf.PI));
            float coefficient = Mathf.Clamp01(
                2f * Mathf.PI * cutoff / SampleRate);
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            fast += coefficient * (white - fast);
            slow += 0.02f * (white - slow);
            float bandPassed = fast - slow;
            float envelope = Mathf.Sin(rate * Mathf.PI);
            buffer[i] = bandPassed * envelope * 1.5f;
        }
        return Normalize(buffer, 0.75f);
    }

    // 打撃：低く落ちる音＋短いノイズ
    private static float[] MakeHit()
    {
        float[] buffer = NewBuffer(0.14f);
        AddTone(buffer, 0f, 0.13f, 190f, 65f, Wave.Triangle, 0.9f, 2f);
        AddTone(buffer, 0f, 0.07f, 420f, 180f, Wave.Square, 0.25f, 2.5f);
        AddNoise(buffer, 0f, 0.06f, 0.8f, 6000f, 1200f, 202, 2f);
        return Normalize(buffer, 0.85f);
    }

    private static float[] MakeJump()
    {
        float[] buffer = NewBuffer(0.2f);
        AddTone(buffer, 0f, 0.19f, 290f, 740f, Wave.Sine, 0.65f, 0.8f);
        AddTone(buffer, 0f, 0.19f, 580f, 1480f, Wave.Triangle, 0.18f, 1f);
        return Normalize(buffer, 0.7f);
    }

    private static float[] MakeHurt()
    {
        float[] buffer = NewBuffer(0.28f);
        AddTone(buffer, 0f, 0.26f, 330f, 110f, Wave.Saw, 0.45f, 1.2f);
        AddTone(buffer, 0f, 0.26f, 165f, 82f, Wave.Square, 0.35f, 1.2f);
        AddNoise(buffer, 0f, 0.1f, 0.45f, 3500f, 700f, 303, 2f);
        return Normalize(buffer, 0.8f);
    }

    // 上昇アルペジオ
    private static float[] MakePickup()
    {
        float[] buffer = NewBuffer(0.38f);
        float[] notes = { 76f, 81f, 88f, 93f }; // E5 A5 E6 A6
        for (int i = 0; i < notes.Length; i++)
        {
            AddNote(buffer, i * 0.07f, 0.16f, notes[i],
                Wave.Square, 0.32f, 1.4f);
            AddNote(buffer, i * 0.07f, 0.16f, notes[i] + 12f,
                Wave.Sine, 0.12f, 1.6f);
        }
        return Normalize(buffer, 0.7f);
    }

    private static float[] MakeExplosion()
    {
        float[] buffer = NewBuffer(0.75f);
        AddNoise(buffer, 0f, 0.72f, 1.6f, 5200f, 180f, 404, 1.7f);
        AddTone(buffer, 0f, 0.65f, 105f, 34f, Wave.Sine, 0.95f, 1.5f);
        AddNoise(buffer, 0.02f, 0.25f, 0.7f, 9000f, 2500f, 405, 2.2f);
        return Normalize(buffer, 0.95f);
    }

    // 投擲：回転しながら飛ぶような上昇音
    private static float[] MakeThrow()
    {
        float[] buffer = NewBuffer(0.28f);
        AddTone(buffer, 0f, 0.26f, 420f, 980f, Wave.Triangle, 0.4f, 0.7f);
        AddNoise(buffer, 0f, 0.24f, 0.55f, 900f, 4200f, 505, 0.9f);
        return Normalize(buffer, 0.65f);
    }

    // 聖水の炎：パチパチ弾けるノイズ
    private static float[] MakeFlame()
    {
        float[] buffer = NewBuffer(0.65f);
        AddNoise(buffer, 0f, 0.62f, 0.85f, 2600f, 900f, 606, 1.1f);
        System.Random random = new System.Random(607);
        for (int i = 0; i < 22; i++)
        {
            float start = (float)random.NextDouble() * 0.5f;
            AddNoise(buffer, start, 0.025f, 0.9f,
                7000f, 3000f, 610 + i, 2.5f);
        }
        AddTone(buffer, 0f, 0.4f, 140f, 70f, Wave.Triangle, 0.22f, 1.4f);
        return Normalize(buffer, 0.75f);
    }

    private static float[] MakeSelect()
    {
        float[] buffer = NewBuffer(0.22f);
        AddNote(buffer, 0f, 0.1f, 81f, Wave.Square, 0.35f, 1.5f);   // A5
        AddNote(buffer, 0.08f, 0.13f, 88f, Wave.Square, 0.35f, 1.5f); // E6
        return Normalize(buffer, 0.65f);
    }

    // ボスのうなり：低音のうねり＋倍音＋息のノイズ
    private static float[] MakeBossRoar()
    {
        float[] buffer = NewBuffer(1.25f);
        System.Random random = new System.Random(707);
        float phase = 0f;
        float lowPassedNoise = 0f;
        for (int i = 0; i < buffer.Length; i++)
        {
            float rate = (float)i / buffer.Length;
            float time = (float)i / SampleRate;
            // 音程がうねりながら下がっていく
            float frequency = Mathf.Lerp(82f, 49f, rate)
                + Mathf.Sin(time * 23f) * 7f;
            phase += frequency / SampleRate;
            float saw = 2f * (phase - Mathf.Floor(phase + 0.5f));
            float sub = Mathf.Sin(phase * Mathf.PI * 2f);
            float growl = 0.65f + 0.35f * Mathf.Sin(time * 31f);
            float white = (float)(random.NextDouble() * 2.0 - 1.0);
            lowPassedNoise += 0.08f * (white - lowPassedNoise);
            float envelope = Mathf.Sin(Mathf.Min(1f, rate * 1.15f) * Mathf.PI);
            buffer[i] = (saw * 0.42f + sub * 0.55f
                + lowPassedNoise * 0.5f) * growl * envelope;
        }
        return Normalize(buffer, 0.9f);
    }


    // テレポート：高音が吸い込まれるように落ちる＋風切りノイズ
    private static float[] MakeTeleport()
    {
        float[] buffer = NewBuffer(0.36f);
        AddTone(buffer, 0f, 0.32f, 1560f, 390f, Wave.Sine, 0.5f, 0.9f);
        AddTone(buffer, 0f, 0.32f, 2340f, 585f, Wave.Triangle, 0.22f, 0.9f);
        AddNoise(buffer, 0f, 0.3f, 0.7f, 1200f, 7000f, 808, 1.2f);
        // 現れる側の短い上昇音を重ねて往復感を出す
        AddTone(buffer, 0.22f, 0.13f, 520f, 1240f, Wave.Sine, 0.3f, 1.1f);
        return Normalize(buffer, 0.7f);
    }

    // 重い着地：地響きの低音＋砕けるノイズ
    private static float[] MakeSlam()
    {
        float[] buffer = NewBuffer(0.75f);
        AddTone(buffer, 0f, 0.7f, 92f, 28f, Wave.Sine, 1.1f, 1.6f);
        AddTone(buffer, 0.04f, 0.5f, 64f, 30f, Wave.Triangle, 0.7f, 1.8f);
        AddNoise(buffer, 0f, 0.55f, 1.3f, 900f, 120f, 909, 1.8f);
        AddNoise(buffer, 0f, 0.08f, 0.8f, 8000f, 2500f, 910, 2.5f);
        return Normalize(buffer, 0.95f);
    }

    // 炎柱の予告：短い警告音2回（半音下がって不安感を出す）
    private static float[] MakeWarn()
    {
        float[] buffer = NewBuffer(0.32f);
        AddNote(buffer, 0f, 0.09f, 88f, Wave.Square, 0.34f, 1.2f);    // E6
        AddNote(buffer, 0.13f, 0.14f, 87f, Wave.Square, 0.38f, 1.0f); // Eb6
        AddNote(buffer, 0.13f, 0.14f, 75f, Wave.Saw, 0.16f, 1.0f);    // Eb5の影
        return Normalize(buffer, 0.7f);
    }

    // 衝撃波：地面を這うゴロゴロした低音ノイズのうねり
    private static float[] MakeShockwave()
    {
        float[] buffer = NewBuffer(0.85f);
        AddTone(buffer, 0f, 0.8f, 58f, 34f, Wave.Sine, 0.9f, 1.3f);
        // 断続的なうねりで「這ってくる」感じにする
        for (int i = 0; i < 7; i++)
        {
            float start = i * 0.1f;
            float amplitude = 1.25f * (1f - i * 0.09f);
            AddNoise(buffer, start, 0.16f, amplitude,
                520f, 160f, 1010 + i, 1.4f);
        }
        AddNoise(buffer, 0f, 0.2f, 0.6f, 3000f, 900f, 1020, 2.2f);
        return Normalize(buffer, 0.9f);
    }

    // ------------------------------------------------------------------
    // BGM：Aマイナーの8小節チップチューン
    // コード進行 Am | Am | F | G | Am | Am | Dm | E
    // ステージ2は+2半音・140BPM、ステージ3は+3半音・148BPM
    // ------------------------------------------------------------------

    private static float[] MakeBgm(int stage)
    {
        float bpm = stage == 1 ? 132f : stage == 2 ? 140f : 148f;
        float transpose = stage == 1 ? 0f : stage == 2 ? 2f : 3f;
        float beatSeconds = 60f / bpm;
        float barSeconds = beatSeconds * 4f;
        float[] buffer = NewBuffer(barSeconds * 8f);

        // 各小節のコード（ルート音と構成音、MIDIノート番号）
        float[] roots = { 45f, 45f, 41f, 43f, 45f, 45f, 50f, 40f };
        float[][] chordTones =
        {
            new[] { 57f, 60f, 64f }, // Am: A C E
            new[] { 57f, 60f, 64f },
            new[] { 53f, 57f, 60f }, // F: F A C
            new[] { 55f, 59f, 62f }, // G: G B D
            new[] { 57f, 60f, 64f },
            new[] { 57f, 60f, 64f },
            new[] { 50f, 53f, 57f }, // Dm: D F A
            new[] { 52f, 56f, 59f }  // E: E G# B（和声的短音階）
        };

        // リード旋律（8分音符×8、-1は休符）
        float[][] melody =
        {
            new[] { 69f, -1f, 72f, 76f, 74f, 72f, 71f, 69f },
            new[] { 76f, -1f, 74f, 72f, 74f, 76f, 79f, 76f },
            new[] { 77f, -1f, 76f, 74f, 72f, 69f, 72f, 74f },
            new[] { 71f, -1f, 74f, 79f, 74f, 71f, 67f, 71f },
            new[] { 69f, 72f, 76f, 81f, 79f, 76f, 74f, 72f },
            new[] { 71f, 72f, 74f, 76f, 74f, 72f, 71f, -1f },
            new[] { 74f, 77f, 81f, 79f, 77f, 76f, 74f, 73f },
            new[] { 76f, -1f, 71f, 68f, 71f, 76f, -1f, -1f }
        };

        int[] arpPattern = { 0, 1, 2, 1, 0, 1, 2, 1, 0, 1, 2, 1, 0, 1, 2, 1 };

        for (int bar = 0; bar < 8; bar++)
        {
            float barStart = bar * barSeconds;
            float root = roots[bar] + transpose;
            float[] tones = chordTones[bar];

            // ベース：8分音符でルートとオクターブ上を往復
            for (int eighth = 0; eighth < 8; eighth++)
            {
                float note = root + (eighth % 2 == 1 ? 12f : 0f);
                if (eighth == 7) note = root + 7f; // 小節末は5度で次へつなぐ
                AddNote(buffer, barStart + eighth * beatSeconds * 0.5f,
                    beatSeconds * 0.48f, note, Wave.Triangle, 0.5f, 0.7f);
            }

            // アルペジオ：16分音符でコードトーンを循環
            for (int sixteenth = 0; sixteenth < 16; sixteenth++)
            {
                float note = tones[arpPattern[sixteenth]] + 12f + transpose;
                AddNote(buffer, barStart + sixteenth * beatSeconds * 0.25f,
                    beatSeconds * 0.24f, note, Wave.Square, 0.11f, 1.1f);
            }

            // リード旋律
            for (int eighth = 0; eighth < 8; eighth++)
            {
                float note = melody[bar][eighth];
                if (note < 0f) continue;
                float start = barStart + eighth * beatSeconds * 0.5f;
                AddNote(buffer, start, beatSeconds * 0.52f,
                    note + transpose, Wave.Square, 0.3f, 0.55f);
                // 1オクターブ下の影を薄く重ねて厚みを出す
                AddNote(buffer, start, beatSeconds * 0.52f,
                    note - 12f + transpose, Wave.Triangle, 0.14f, 0.55f);
            }

            // ドラム：キック（1・3拍）、スネア（2・4拍）、ハット（裏拍）
            for (int beat = 0; beat < 4; beat++)
            {
                float beatStart = barStart + beat * beatSeconds;
                if (beat % 2 == 0)
                {
                    AddTone(buffer, beatStart, 0.14f, 130f, 45f,
                        Wave.Sine, 0.65f, 2f);
                }
                else
                {
                    AddNoise(buffer, beatStart, 0.11f, 0.5f,
                        6500f, 2200f, 900 + bar * 4 + beat, 2f);
                }
                AddNoise(buffer, beatStart + beatSeconds * 0.5f, 0.045f,
                    0.22f, 9000f, 6000f, 950 + bar * 4 + beat, 2.5f);
            }
        }

        return Normalize(buffer, 0.85f);
    }


    // ------------------------------------------------------------------
    // ボス戦BGM：Dマイナー（和声的短音階＋半音の隣接音）の8小節ループ
    // コード進行 Dm | Dm | Bb | A | Dm | Dm | Gm | A、156BPM
    // 16分音符のベース・オスティナートとティンパニで緊迫感を出す
    // ------------------------------------------------------------------

    private static float[] MakeBossBgm()
    {
        float bpm = 156f;
        float beatSeconds = 60f / bpm;
        float barSeconds = beatSeconds * 4f;
        float[] buffer = NewBuffer(barSeconds * 8f);

        float[] roots = { 38f, 38f, 46f, 45f, 38f, 38f, 43f, 45f };
        float[][] chordTones =
        {
            new[] { 50f, 53f, 57f }, // Dm: D F A
            new[] { 50f, 53f, 57f },
            new[] { 46f, 50f, 53f }, // Bb: Bb D F
            new[] { 45f, 49f, 52f }, // A: A C# E
            new[] { 50f, 53f, 57f },
            new[] { 50f, 53f, 57f },
            new[] { 43f, 46f, 50f }, // Gm: G Bb D
            new[] { 45f, 49f, 52f }
        };

        // リード旋律（8分音符×8、-1は休符）。
        // C#（導音）とEb（半音上の隣接音）で張り詰めた動きにする
        float[][] melody =
        {
            new[] { 81f, -1f, 77f, 76f, 74f, -1f, 73f, 74f },
            new[] { 77f, -1f, 79f, 77f, 76f, 74f, 75f, 74f },
            new[] { 70f, -1f, 74f, 77f, 82f, 81f, 77f, 74f },
            new[] { 76f, -1f, 73f, 76f, 81f, -1f, 80f, 81f },
            new[] { 74f, 77f, 81f, 86f, 84f, 81f, 79f, 77f },
            new[] { 76f, 77f, 79f, 81f, 79f, 77f, 75f, 74f },
            new[] { 79f, -1f, 82f, 79f, 77f, 74f, 70f, 74f },
            new[] { 73f, -1f, 76f, 81f, 80f, 76f, 73f, -1f }
        };

        int[] arpPattern = { 2, 1, 0, 1, 2, 1, 0, 1, 2, 1, 0, 1, 2, 1, 0, 1 };

        for (int bar = 0; bar < 8; bar++)
        {
            float barStart = bar * barSeconds;
            float root = roots[bar];
            float[] tones = chordTones[bar];

            // ベース：16分音符のオスティナート（ルート連打＋オクターブ）
            for (int sixteenth = 0; sixteenth < 16; sixteenth++)
            {
                float note = root + (sixteenth % 4 == 2 ? 12f : 0f);
                if (sixteenth == 14) note = root + 1f; // 半音で次小節へ食い込む
                AddNote(buffer, barStart + sixteenth * beatSeconds * 0.25f,
                    beatSeconds * 0.23f, note, Wave.Triangle, 0.5f, 0.8f);
                AddNote(buffer, barStart + sixteenth * beatSeconds * 0.25f,
                    beatSeconds * 0.23f, note, Wave.Saw, 0.12f, 1f);
            }

            // アルペジオ：下降形でコードトーンを循環
            for (int sixteenth = 0; sixteenth < 16; sixteenth++)
            {
                float note = tones[arpPattern[sixteenth]] + 12f;
                AddNote(buffer, barStart + sixteenth * beatSeconds * 0.25f,
                    beatSeconds * 0.24f, note, Wave.Square, 0.1f, 1.1f);
            }

            // コードのスタブ（1拍目と3拍目の裏）
            foreach (float stabBeat in new[] { 0f, 2.5f })
            {
                foreach (float tone in tones)
                {
                    AddNote(buffer, barStart + stabBeat * beatSeconds,
                        beatSeconds * 0.4f, tone, Wave.Saw, 0.13f, 1.6f);
                }
            }

            // リード旋律
            for (int eighth = 0; eighth < 8; eighth++)
            {
                float note = melody[bar][eighth];
                if (note < 0f) continue;
                float start = barStart + eighth * beatSeconds * 0.5f;
                AddNote(buffer, start, beatSeconds * 0.52f,
                    note, Wave.Square, 0.3f, 0.55f);
                AddNote(buffer, start, beatSeconds * 0.52f,
                    note - 12f, Wave.Triangle, 0.14f, 0.55f);
            }

            // ティンパニ：ルート音程の低音を1・3拍に（4・8小節は4拍も）
            float timpaniFreq = MidiToFrequency(root);
            for (int beat = 0; beat < 4; beat++)
            {
                bool hit = beat % 2 == 0
                    || ((bar == 3 || bar == 7) && beat == 3);
                if (!hit) continue;
                AddTone(buffer, barStart + beat * beatSeconds, 0.32f,
                    timpaniFreq * 1.4f, timpaniFreq * 0.94f,
                    Wave.Sine, 0.85f, 1.7f);
                AddNoise(buffer, barStart + beat * beatSeconds, 0.05f,
                    0.3f, 1800f, 700f, 1100 + bar * 4 + beat, 2.5f);
            }
            // 最終小節はティンパニのロールで頭へ戻す
            if (bar == 7)
            {
                for (int sixteenth = 8; sixteenth < 16; sixteenth++)
                {
                    float amplitude = 0.3f + (sixteenth - 8) * 0.07f;
                    AddTone(buffer,
                        barStart + sixteenth * beatSeconds * 0.25f, 0.16f,
                        timpaniFreq * 1.3f, timpaniFreq,
                        Wave.Sine, amplitude, 1.8f);
                }
            }

            // ドラム：キック全拍、スネア2・4拍、ハット裏拍
            for (int beat = 0; beat < 4; beat++)
            {
                float beatStart = barStart + beat * beatSeconds;
                AddTone(buffer, beatStart, 0.13f, 140f, 46f,
                    Wave.Sine, 0.6f, 2f);
                if (beat % 2 == 1)
                {
                    AddNoise(buffer, beatStart, 0.11f, 0.5f,
                        6500f, 2200f, 1200 + bar * 4 + beat, 2f);
                }
                AddNoise(buffer, beatStart + beatSeconds * 0.5f, 0.04f,
                    0.2f, 9000f, 6000f, 1250 + bar * 4 + beat, 2.5f);
            }
        }

        return Normalize(buffer, 0.85f);
    }

    // ------------------------------------------------------------------
    // ジングル
    // ------------------------------------------------------------------

    // クリア：上昇するファンファーレ
    private static float[] MakeClearJingle()
    {
        float[] buffer = NewBuffer(1.7f);
        float[] notes = { 69f, 72f, 76f, 81f }; // A4 C5 E5 A5
        for (int i = 0; i < notes.Length; i++)
        {
            float start = i * 0.16f;
            float duration = i == notes.Length - 1 ? 0.95f : 0.22f;
            AddNote(buffer, start, duration, notes[i],
                Wave.Square, 0.34f, 0.7f);
            AddNote(buffer, start, duration, notes[i] - 12f,
                Wave.Triangle, 0.24f, 0.7f);
        }
        // 最後の和音
        float chordStart = 0.64f;
        float[] chord = { 57f, 60f, 64f, 69f };
        foreach (float note in chord)
        {
            AddNote(buffer, chordStart, 0.95f, note,
                Wave.Triangle, 0.18f, 0.8f);
        }
        return Normalize(buffer, 0.8f);
    }

    // ゲームオーバー：沈む下降フレーズ
    private static float[] MakeGameOverJingle()
    {
        float[] buffer = NewBuffer(2.2f);
        float[] notes = { 69f, 65f, 64f, 57f }; // A4 F4 E4 A3
        float[] starts = { 0f, 0.42f, 0.84f, 1.26f };
        for (int i = 0; i < notes.Length; i++)
        {
            float duration = i == notes.Length - 1 ? 0.9f : 0.48f;
            AddNote(buffer, starts[i], duration, notes[i],
                Wave.Triangle, 0.45f, 0.65f);
            AddNote(buffer, starts[i], duration, notes[i] - 12f,
                Wave.Sine, 0.3f, 0.65f);
        }
        return Normalize(buffer, 0.8f);
    }

    // エンディング：少し長めの穏やかな旋律＋アルペジオ
    private static float[] MakeEndingJingle()
    {
        float beatSeconds = 60f / 96f;
        float[] buffer = NewBuffer(beatSeconds * 16f + 1.2f);

        // コード進行 Am | F | C | E（各1小節）
        float[][] chords =
        {
            new[] { 57f, 60f, 64f },
            new[] { 53f, 57f, 60f },
            new[] { 48f, 52f, 55f },
            new[] { 52f, 56f, 59f }
        };
        float[] roots = { 45f, 41f, 36f, 40f };

        // 旋律（2分音符中心、-1は休符ではなく直前音の伸ばし扱いで空ける）
        float[][] melody =
        {
            new[] { 76f, 72f },
            new[] { 77f, 76f },
            new[] { 79f, 76f },
            new[] { 71f, 76f }
        };

        for (int bar = 0; bar < 4; bar++)
        {
            float barStart = bar * beatSeconds * 4f;
            AddNote(buffer, barStart, beatSeconds * 3.8f, roots[bar],
                Wave.Triangle, 0.4f, 0.45f);
            for (int eighth = 0; eighth < 8; eighth++)
            {
                float note = chords[bar][eighth % 3] + 12f;
                AddNote(buffer, barStart + eighth * beatSeconds * 0.5f,
                    beatSeconds * 0.55f, note, Wave.Sine, 0.16f, 0.9f);
            }
            for (int half = 0; half < 2; half++)
            {
                AddNote(buffer, barStart + half * beatSeconds * 2f,
                    beatSeconds * 2.1f, melody[bar][half],
                    Wave.Square, 0.24f, 0.5f);
            }
        }

        // 締めの和音
        float finalStart = beatSeconds * 16f - beatSeconds * 0.5f;
        float[] finalChord = { 45f, 57f, 60f, 64f, 69f };
        foreach (float note in finalChord)
        {
            AddNote(buffer, finalStart, 0.9f, note,
                Wave.Triangle, 0.2f, 0.7f);
        }
        return Normalize(buffer, 0.8f);
    }
}
