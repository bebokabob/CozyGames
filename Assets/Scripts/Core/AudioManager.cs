using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Процедурный звуковой менеджер (работает в WebGL без внешних аудиофайлов).
/// </summary>
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    public bool IsMuted { get; private set; }

    private AudioSource[] _sources;
    private int _sourceIdx;

    private AudioClip _shootClip;
    private AudioClip _laserClip;
    private AudioClip _rocketClip;
    private AudioClip _hitClip;
    private AudioClip _explosionClip;
    private AudioClip _deathClip;
    private AudioClip _buffClip;
    private AudioClip _damageClip;
    private AudioClip _gameOverClip;
    private AudioClip _victoryClip;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);

        IsMuted = PlayerPrefs.GetInt("Muted", 0) == 1;

        _sources = new AudioSource[8];
        for (int i = 0; i < _sources.Length; i++)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.playOnAwake = false;
            _sources[i] = src;
        }

        GenerateClips();
    }

    private void GenerateClips()
    {
        _shootClip = CreateTone("SFX_Shoot", 0.07f, 720f, 340f, 0.20f, false);
        _laserClip = CreateLaserTone("SFX_Laser", 0.14f, 1560f, 410f, 0.26f);
        _rocketClip = CreateTone("SFX_Rocket", 0.22f, 240f, 55f, 0.34f, true);
        _hitClip = CreateTone("SFX_Hit", 0.05f, 260f, 120f, 0.20f, true);
        _explosionClip = CreateTone("SFX_Explosion", 0.28f, 160f, 45f, 0.45f, true);
        _deathClip = CreateTone("SFX_Death", 0.14f, 320f, 90f, 0.25f, false);
        _buffClip = CreateArpeggio("SFX_Buff", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.06f, 0.30f);
        _damageClip = CreateTone("SFX_PlayerHit", 0.22f, 180f, 65f, 0.40f, true);
        _gameOverClip = CreateArpeggio("SFX_GameOver", new[] { 392f, 349.23f, 311.13f, 261.63f }, 0.14f, 0.35f);
        _victoryClip = CreateArpeggio("SFX_Victory", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.51f }, 0.085f, 0.34f);
    }

    private AudioClip CreateLaserTone(string clipName, float duration, float startFreq, float endFreq, float volume)
    {
        int sampleRate = 22050;
        int samples = Mathf.Max(1, Mathf.FloorToInt(sampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;
        float subPhase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = Mathf.Pow(1f - t, 1.35f);
            float freq = Mathf.Lerp(startFreq, endFreq, t * t);
            phase += 2f * Mathf.PI * freq / sampleRate;
            subPhase += 2f * Mathf.PI * (freq * 1.5f) / sampleRate;
            float wave = Mathf.Sin(phase) * 0.65f + Mathf.Sign(Mathf.Sin(subPhase)) * 0.20f;
            data[i] = wave * env * volume;
        }

        var clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateTone(string clipName, float duration, float startFreq, float endFreq, float volume, bool addNoise)
    {
        int sampleRate = 22050;
        int samples = Mathf.Max(1, Mathf.FloorToInt(sampleRate * duration));
        float[] data = new float[samples];
        float phase = 0f;

        for (int i = 0; i < samples; i++)
        {
            float t = (float)i / samples;
            float env = (1f - t) * (1f - t);
            float freq = Mathf.Lerp(startFreq, endFreq, t);
            phase += 2f * Mathf.PI * freq / sampleRate;

            float wave = Mathf.Sin(phase);
            if (addNoise)
                wave = wave * 0.5f + Random.Range(-0.5f, 0.5f);

            data[i] = wave * env * volume;
        }

        var clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private AudioClip CreateArpeggio(string clipName, float[] freqs, float noteDur, float volume)
    {
        int sampleRate = 22050;
        int noteSamples = Mathf.FloorToInt(sampleRate * noteDur);
        int totalSamples = noteSamples * freqs.Length;
        float[] data = new float[totalSamples];

        for (int n = 0; n < freqs.Length; n++)
        {
            float freq = freqs[n];
            float phase = 0f;
            for (int i = 0; i < noteSamples; i++)
            {
                float t = (float)i / noteSamples;
                float env = 1f - t * 0.7f;
                phase += 2f * Mathf.PI * freq / sampleRate;
                data[n * noteSamples + i] = Mathf.Sin(phase) * env * volume;
            }
        }

        var clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
        clip.SetData(data, 0);
        return clip;
    }

    private void Play(AudioClip clip, float pitchJitter = 0.05f)
    {
        if (IsMuted || clip == null || _sources == null) return;
        var src = _sources[_sourceIdx];
        _sourceIdx = (_sourceIdx + 1) % _sources.Length;
        src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
        src.PlayOneShot(clip);
    }

    public void ToggleMute()
    {
        IsMuted = !IsMuted;
        PlayerPrefs.SetInt("Muted", IsMuted ? 1 : 0);
    }

    public void PlayShoot() => Play(_shootClip, 0.08f);
    public void PlayLaserShoot() => Play(_laserClip, 0.04f);
    public void PlayRocketShoot() => Play(_rocketClip, 0.06f);
    public void PlayHit() => Play(_hitClip, 0.1f);
    public void PlayExplosion() => Play(_explosionClip, 0.08f);
    public void PlayEnemyDeath() => Play(_deathClip, 0.12f);
    public void PlayBuffPickup() => Play(_buffClip, 0.02f);
    public void PlayPlayerDamage() => Play(_damageClip, 0.03f);
    public void PlayGameOver() => Play(_gameOverClip, 0f);
    public void PlayVictory() => Play(_victoryClip, 0f);
}
