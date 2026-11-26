using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Акустический процедурный звуковой менеджер (44.1 kHz, фильтрация, сатурация и вариации без резких системных писков).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public bool IsMuted { get; private set; }

    private const int SampleRate = 44100;

    private AudioSource[] _sources;
    private int _sourceIdx;

    private AudioClip[] _rifleClips;
    private AudioClip[] _minigunClips;
    private AudioClip[] _laserClips;
    private AudioClip[] _rocketClips;
    private AudioClip[] _hitClips;
    private AudioClip[] _explosionClips;
    private AudioClip[] _deathClips;
    private AudioClip _shieldHitClip;
    private AudioClip _buffClip;
    private AudioClip _shopBuyClip;
    private AudioClip _switchClip;
    private AudioClip _damageClip;
    private AudioClip _gameOverClip;
    private AudioClip _victoryClip;

    private float _lastHitTime;
    private float _lastDeathTime;
    private float _lastMinigunTime;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        IsMuted = PlayerPrefs.GetInt("Muted", 0) == 1;

        _sources = new AudioSource[12];
        for (int i = 0; i < _sources.Length; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            _sources[i] = src;
        }

        GenerateAllClips();
    }

    private void GenerateAllClips()
    {
        _rifleClips = new[]
        {
            BuildGunshot("SFX_Rifle_0", 0.115f, 185f, 52f, 3800f, 750f, 0.25f, 101),
            BuildGunshot("SFX_Rifle_1", 0.115f, 198f, 56f, 4100f, 800f, 0.25f, 202),
            BuildGunshot("SFX_Rifle_2", 0.115f, 174f, 48f, 3500f, 700f, 0.25f, 303),
        };

        _minigunClips = new[]
        {
            BuildGunshot("SFX_Minigun_0", 0.068f, 165f, 64f, 3100f, 920f, 0.17f, 401),
            BuildGunshot("SFX_Minigun_1", 0.068f, 178f, 68f, 3300f, 980f, 0.17f, 402),
            BuildGunshot("SFX_Minigun_2", 0.068f, 154f, 60f, 2900f, 860f, 0.17f, 403),
            BuildGunshot("SFX_Minigun_3", 0.068f, 170f, 66f, 3200f, 900f, 0.17f, 404),
        };

        _laserClips = new[]
        {
            BuildLaserShot("SFX_Laser_0", 0.22f, 1050f, 175f, 0.23f, 501),
            BuildLaserShot("SFX_Laser_1", 0.22f, 1120f, 190f, 0.23f, 502),
        };

        _rocketClips = new[]
        {
            BuildRocketLaunch("SFX_Rocket_0", 0.34f, 0.30f, 601),
            BuildRocketLaunch("SFX_Rocket_1", 0.34f, 0.30f, 602),
        };

        _hitClips = new[]
        {
            BuildImpactThud("SFX_Hit_0", 0.058f, 155f, 54f, 1050f, 0.18f, 701),
            BuildImpactThud("SFX_Hit_1", 0.058f, 170f, 58f, 1150f, 0.18f, 702),
            BuildImpactThud("SFX_Hit_2", 0.058f, 140f, 50f, 960f, 0.18f, 703),
        };

        _explosionClips = new[]
        {
            BuildExplosion("SFX_Explosion_0", 0.52f, 0.42f, 801),
            BuildExplosion("SFX_Explosion_1", 0.52f, 0.42f, 802),
        };

        _deathClips = new[]
        {
            BuildImpactThud("SFX_Death_0", 0.145f, 160f, 46f, 780f, 0.22f, 901),
            BuildImpactThud("SFX_Death_1", 0.145f, 142f, 42f, 720f, 0.22f, 902),
            BuildImpactThud("SFX_Death_2", 0.145f, 174f, 50f, 820f, 0.22f, 903),
        };

        _shieldHitClip = BuildWarmChimeChord("SFX_ShieldHit", new[] { 440f, 659.25f, 880f }, 0.025f, 0.17f, 0.22f, 85f);
        _buffClip      = BuildWarmChimeChord("SFX_Buff", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.052f, 0.22f, 0.24f, 0f);
        _shopBuyClip   = BuildWarmChimeChord("SFX_ShopBuy", new[] { 659.25f, 987.77f }, 0.045f, 0.16f, 0.22f, 120f);
        _switchClip    = BuildMechanicalClick("SFX_Switch", 0.075f, 0.18f, 1001);
        _damageClip    = BuildImpactThud("SFX_PlayerDamage", 0.24f, 112f, 34f, 620f, 0.38f, 1101);
        _victoryClip   = BuildWarmFanfare("SFX_Victory", new[] { 392.00f, 493.88f, 587.33f, 783.99f }, 0.12f, 0.26f);
        _gameOverClip  = BuildWarmFanfare("SFX_GameOver", new[] { 349.23f, 311.13f, 261.63f, 196.00f }, 0.16f, 0.24f);
    }

    private static float NextSignedNoise(ref uint state)
    {
        state = state * 1664525u + 1013904223u;
        return ((state >> 8) / 16777216f) * 2f - 1f;
    }

    private static float SoftClip(float x)
    {
        // Быстрая мягкая сатурация (вместо жёсткого цифрового клиппинга)
        return x / (1f + Mathf.Abs(x));
    }

    private static float LpfAlpha(float cutoffHz)
    {
        float rc = 1f / (2f * Mathf.PI * Mathf.Max(20f, cutoffHz));
        float dt = 1f / SampleRate;
        return dt / (rc + dt);
    }

    private static AudioClip CreateClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, SampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip BuildGunshot(string name, float dur, float bodyStartHz, float bodyEndHz, float cutStart, float cutEnd, float vol, uint seed)
    {
        int n = Mathf.FloorToInt(SampleRate * dur);
        float[] data = new float[n];
        float bodyPhase = 0f;
        float lp = 0f;
        float hpPrevX = 0f, hpPrevY = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float envClick = Mathf.Exp(-t * 42f);
            float envBody = Mathf.Exp(-t * 22f);
            float envTail = Mathf.Exp(-t * 14f);

            float fBody = Mathf.Lerp(bodyStartHz, bodyEndHz, Mathf.Pow(t, 0.45f));
            bodyPhase += 2f * Mathf.PI * fBody / SampleRate;
            float body = Mathf.Sin(bodyPhase) * 0.72f + Mathf.Sin(bodyPhase * 2f) * 0.18f;

            float rawNoise = NextSignedNoise(ref seed);
            float a = LpfAlpha(Mathf.Lerp(cutStart, cutEnd, Mathf.Pow(t, 0.4f)));
            lp += a * (rawNoise - lp);
            // Лёгкий high-pass убирает грязь ниже ~160 Гц в шумовой составляющей
            float hp = lp - hpPrevX + 0.96f * hpPrevY;
            hpPrevX = lp;
            hpPrevY = hp;

            float attack = Mathf.Clamp01(i / (0.002f * SampleRate));
            float sample = body * envBody * 0.65f + hp * envTail * 0.95f + rawNoise * envClick * 0.35f;
            float fadeOut = (t > 0.85f) ? Mathf.InverseLerp(1f, 0.85f, t) : 1f;
            data[i] = SoftClip(sample * 1.6f) * attack * fadeOut * vol;
        }
        return CreateClip(name, data);
    }

    private AudioClip BuildLaserShot(string name, float dur, float startHz, float endHz, float vol, uint seed)
    {
        int n = Mathf.FloorToInt(SampleRate * dur);
        float[] data = new float[n];
        float p1 = 0f, p2 = 0f, pSub = 0f;
        float lp = 0f, noiseLp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float attack = Mathf.Clamp01(i / (0.004f * SampleRate));
            float env = Mathf.Exp(-t * 6.5f) * (1f - t * 0.2f);
            float subEnv = Mathf.Exp(-t * 14f);

            float freq = endHz + (startHz - endHz) * Mathf.Exp(-t * 5.8f);
            p1 += 2f * Mathf.PI * freq / SampleRate;
            p2 += 2f * Mathf.PI * (freq * 1.007f) / SampleRate;
            pSub += 2f * Mathf.PI * Mathf.Lerp(120f, 40f, Mathf.Pow(t, 0.5f)) / SampleRate;

            // Мягкая FM-насыщенная волна вместо резкого меандра
            float fm = Mathf.Sin(p1 * 2f) * (1.2f * Mathf.Exp(-t * 4f));
            float tone = Mathf.Sin(p1 + fm) * 0.55f + Mathf.Sin(p2) * 0.35f;
            float a = LpfAlpha(Mathf.Lerp(3800f, 650f, t));
            lp += a * (tone - lp);

            float rawN = NextSignedNoise(ref seed);
            noiseLp += LpfAlpha(Mathf.Lerp(2600f, 500f, t)) * (rawN - noiseLp);

            float mix = lp * env * 0.72f + Mathf.Sin(pSub) * subEnv * 0.45f + noiseLp * env * 0.25f;
            float fadeOut = (t > 0.85f) ? Mathf.InverseLerp(1f, 0.85f, t) : 1f;
            data[i] = SoftClip(mix * 1.45f) * attack * fadeOut * vol;
        }
        return CreateClip(name, data);
    }

    private AudioClip BuildRocketLaunch(string name, float dur, float vol, uint seed)
    {
        int n = Mathf.FloorToInt(SampleRate * dur);
        float[] data = new float[n];
        float thumpPhase = 0f;
        float lp1 = 0f, lp2 = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float thumpEnv = Mathf.Exp(-t * 20f);
            float whooshEnv = Mathf.Clamp01(t / 0.09f) * Mathf.Exp(-(Mathf.Max(0f, t - 0.06f)) * 4.8f);

            float f = Mathf.Lerp(108f, 38f, Mathf.Pow(t, 0.45f));
            thumpPhase += 2f * Mathf.PI * f / SampleRate;
            float thump = Mathf.Sin(thumpPhase);

            float rawN = NextSignedNoise(ref seed);
            float a = LpfAlpha(Mathf.Lerp(1900f, 340f, t));
            lp1 += a * (rawN - lp1);
            lp2 += a * (lp1 - lp2);

            float fadeOut = (t > 0.86f) ? Mathf.InverseLerp(1f, 0.86f, t) : 1f;
            data[i] = SoftClip((thump * thumpEnv * 0.75f + lp2 * whooshEnv * 1.35f) * 1.4f) * fadeOut * vol;
        }
        return CreateClip(name, data);
    }

    private AudioClip BuildImpactThud(string name, float dur, float startHz, float endHz, float maxCut, float vol, uint seed)
    {
        int n = Mathf.FloorToInt(SampleRate * dur);
        float[] data = new float[n];
        float phase = 0f;
        float lp = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float attack = Mathf.Clamp01(i / (0.002f * SampleRate));
            float env = Mathf.Exp(-t * 9.5f) * (1f - t);

            float f = Mathf.Lerp(startHz, endHz, Mathf.Pow(t, 0.5f));
            phase += 2f * Mathf.PI * f / SampleRate;

            float rawN = NextSignedNoise(ref seed);
            lp += LpfAlpha(Mathf.Lerp(maxCut, 180f, t)) * (rawN - lp);

            float mix = (Mathf.Sin(phase) * 0.65f + lp * 0.65f) * env;
            data[i] = SoftClip(mix * 1.4f) * attack * vol;
        }
        return CreateClip(name, data);
    }

    private AudioClip BuildExplosion(string name, float dur, float vol, uint seed)
    {
        int n = Mathf.FloorToInt(SampleRate * dur);
        float[] data = new float[n];
        float subPhase = 0f;
        float lp1 = 0f, lp2 = 0f;

        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            float crackEnv = Mathf.Exp(-t * 36f);
            float boomEnv = Mathf.Exp(-t * 6.2f);
            float subEnv = Mathf.Exp(-t * 8.5f);

            float fSub = Mathf.Lerp(92f, 24f, Mathf.Pow(t, 0.4f));
            subPhase += 2f * Mathf.PI * fSub / SampleRate;
            float sub = Mathf.Sin(subPhase) + Mathf.Sin(subPhase * 1.5f) * 0.25f;

            float rawN = NextSignedNoise(ref seed);
            float a = LpfAlpha(Mathf.Lerp(1600f, 130f, Mathf.Pow(t, 0.55f)));
            lp1 += a * (rawN - lp1);
            lp2 += a * (lp1 - lp2);

            float attack = Mathf.Clamp01(i / (0.003f * SampleRate));
            float fadeOut = (t > 0.85f) ? Mathf.InverseLerp(1f, 0.85f, t) : 1f;
            float mix = sub * subEnv * 0.65f + lp2 * boomEnv * 1.45f + rawN * crackEnv * 0.28f;
            data[i] = SoftClip(mix * 1.5f) * attack * fadeOut * vol;
        }
        return CreateClip(name, data);
    }

    private AudioClip BuildWarmChimeChord(string name, float[] notes, float staggerSec, float noteDecayDur, float vol, float thumpHz)
    {
        float totalDur = notes.Length * staggerSec + noteDecayDur;
        int n = Mathf.FloorToInt(SampleRate * totalDur);
        float[] data = new float[n];

        for (int k = 0; k < notes.Length; k++)
        {
            int startSample = Mathf.FloorToInt(k * staggerSec * SampleRate);
            float f = notes[k];
            float p1 = 0f, p2 = 0f, p3 = 0f;
            for (int i = startSample; i < n; i++)
            {
                float dt = (float)(i - startSample) / SampleRate;
                float att = Mathf.Clamp01(dt / 0.006f);
                float env = att * Mathf.Exp(-dt / (noteDecayDur * 0.38f));
                p1 += 2f * Mathf.PI * f / SampleRate;
                p2 += 2f * Mathf.PI * (f * 2f) / SampleRate;
                p3 += 2f * Mathf.PI * (f * 3f) / SampleRate;
                float voice = (Mathf.Sin(p1) * 0.72f + Mathf.Sin(p2) * 0.20f * Mathf.Exp(-dt * 18f) + Mathf.Sin(p3) * 0.06f * Mathf.Exp(-dt * 28f)) * env;
                data[i] += voice * 0.45f;
            }
        }

        if (thumpHz > 0f)
        {
            float tp = 0f;
            for (int i = 0; i < Mathf.Min(n, Mathf.FloorToInt(SampleRate * 0.09f)); i++)
            {
                float t = (float)i / SampleRate;
                tp += 2f * Mathf.PI * Mathf.Lerp(thumpHz * 1.4f, thumpHz * 0.6f, t * 11f) / SampleRate;
                data[i] += Mathf.Sin(tp) * Mathf.Exp(-t * 32f) * 0.35f;
            }
        }

        float lp = 0f;
        float a = LpfAlpha(3600f);
        for (int i = 0; i < n; i++)
        {
            lp += a * (data[i] - lp);
            float t = (float)i / n;
            float fadeOut = (t > 0.85f) ? Mathf.InverseLerp(1f, 0.85f, t) : 1f;
            data[i] = SoftClip(lp * 1.3f) * fadeOut * vol;
        }
        return CreateClip(name, data);
    }

    private AudioClip BuildWarmFanfare(string name, float[] rootFreqs, float stepSec, float vol)
    {
        float noteDur = 0.36f;
        float totalDur = rootFreqs.Length * stepSec + noteDur;
        int n = Mathf.FloorToInt(SampleRate * totalDur);
        float[] data = new float[n];

        for (int k = 0; k < rootFreqs.Length; k++)
        {
            int startSample = Mathf.FloorToInt(k * stepSec * SampleRate);
            float f = rootFreqs[k];
            float p1 = 0f, p5 = 0f, p2 = 0f;
            for (int i = startSample; i < n; i++)
            {
                float dt = (float)(i - startSample) / SampleRate;
                float att = Mathf.Clamp01(dt / 0.015f);
                float env = att * Mathf.Exp(-dt / 0.20f);
                p1 += 2f * Mathf.PI * f / SampleRate;
                p5 += 2f * Mathf.PI * (f * 1.498f) / SampleRate;
                p2 += 2f * Mathf.PI * (f * 2.0f) / SampleRate;
                float warm = (Mathf.Sin(p1) * 0.65f + Mathf.Sin(p5) * 0.22f + Mathf.Sin(p2) * 0.14f) * env;
                data[i] += warm * 0.42f;
            }
        }

        float lp = 0f;
        float a = LpfAlpha(2600f);
        for (int i = 0; i < n; i++)
        {
            lp += a * (data[i] - lp);
            float t = (float)i / n;
            float fadeOut = (t > 0.84f) ? Mathf.InverseLerp(1f, 0.84f, t) : 1f;
            data[i] = SoftClip(lp * 1.25f) * fadeOut * vol;
        }
        return CreateClip(name, data);
    }

    private AudioClip BuildMechanicalClick(string name, float dur, float vol, uint seed)
    {
        int n = Mathf.FloorToInt(SampleRate * dur);
        float[] data = new float[n];
        float lp = 0f;
        float p = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / SampleRate;
            float pulse1 = Mathf.Exp(-t * 140f);
            float t2 = Mathf.Max(0f, t - 0.026f);
            float pulse2 = (t >= 0.026f) ? Mathf.Exp(-t2 * 160f) : 0f;
            p += 2f * Mathf.PI * 520f / SampleRate;
            float rawN = NextSignedNoise(ref seed);
            lp += LpfAlpha(2200f) * (rawN - lp);
            data[i] = SoftClip((lp * 0.7f + Mathf.Sin(p) * 0.35f) * (pulse1 * 0.8f + pulse2)) * vol;
        }
        return CreateClip(name, data);
    }

    private void Play(AudioClip clip, float pitchJitter = 0.05f, float volumeScale = 1f)
    {
        if (IsMuted || clip == null || _sources == null) return;
        var src = _sources[_sourceIdx];
        _sourceIdx = (_sourceIdx + 1) % _sources.Length;
        src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        src.PlayOneShot(clip, volumeScale);
    }

    private void PlayRandom(AudioClip[] clips, float pitchJitter = 0.04f, float volumeScale = 1f)
    {
        if (clips == null || clips.Length == 0) return;
        Play(clips[Random.Range(0, clips.Length)], pitchJitter, volumeScale);
    }

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
        PlayerPrefs.SetInt("Muted", IsMuted ? 1 : 0);
    }

    public void PlayShoot() => PlayRandom(_rifleClips, 0.05f);
    public void PlayMinigunShoot()
    {
        if (Time.unscaledTime - _lastMinigunTime < 0.045f) return;
        _lastMinigunTime = Time.unscaledTime;
        PlayRandom(_minigunClips, 0.06f, 0.88f);
    }
    public void PlayLaserShoot() => PlayRandom(_laserClips, 0.03f);
    public void PlayRocketShoot() => PlayRandom(_rocketClips, 0.04f);

    public void PlayHit()
    {
        if (Time.unscaledTime - _lastHitTime < 0.042f) return;
        _lastHitTime = Time.unscaledTime;
        PlayRandom(_hitClips, 0.08f, 0.85f);
    }

    public void PlayShieldHit() => Play(_shieldHitClip, 0.04f);
    public void PlayExplosion() => PlayRandom(_explosionClips, 0.06f);

    public void PlayEnemyDeath()
    {
        if (Time.unscaledTime - _lastDeathTime < 0.055f) return;
        _lastDeathTime = Time.unscaledTime;
        PlayRandom(_deathClips, 0.08f, 0.90f);
    }

    public void PlayBuffPickup() => Play(_buffClip, 0.02f);
    public void PlayShopBuy() => Play(_shopBuyClip, 0.02f);
    public void PlayWeaponSwitch() => Play(_switchClip, 0.04f);
    public void PlayPlayerDamage() => Play(_damageClip, 0.03f);
    public void PlayGameOver() => Play(_gameOverClip, 0f);
    public void PlayVictory() => Play(_victoryClip, 0f);
}
