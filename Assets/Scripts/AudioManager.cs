using UnityEngine;

public class AudioManager : MonoBehaviour
{
    private static AudioManager _instance;

    private AudioClip   _hitClip;
    private AudioClip   _deathClip;
    private AudioClip   _collectClip;
    private AudioClip   _playerHurtClip;
    private AudioClip   _bossDeathClip;
    private AudioSource _sfx;
    private AudioSource _ambient;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ResetInstance() => _instance = null;

    private void Awake()
    {
        if (_instance != null && _instance != this) { Destroy(gameObject); return; }
        _instance = this;

        _sfx = gameObject.AddComponent<AudioSource>();
        _sfx.spatialBlend = 0f;

        _ambient              = gameObject.AddComponent<AudioSource>();
        _ambient.spatialBlend = 0f;
        _ambient.loop         = true;
        _ambient.volume       = 0.07f;

        const int kRate = 44100;
        _hitClip        = MakeNoiseBurst(0.10f, kRate, 320f, 14f, 42);
        _playerHurtClip = MakeNoiseBurst(0.18f, kRate, 160f,  8f, 43);
        _deathClip      = MakeFalling   (0.30f, kRate, 420f, 70f);
        _collectClip    = MakeRising    (0.22f, kRate, 540f, 1100f);
        _bossDeathClip  = MakeFalling   (0.65f, kRate, 200f, 30f);

        _ambient.clip = MakeDrone(kRate / 2, kRate);
        _ambient.Play();
    }

    public static void PlayHit()        => _instance?._sfx.PlayOneShot(_instance._hitClip,        0.50f);
    public static void PlayPlayerHurt() => _instance?._sfx.PlayOneShot(_instance._playerHurtClip, 0.65f);
    public static void PlayDeath()      => _instance?._sfx.PlayOneShot(_instance._deathClip,      0.60f);
    public static void PlayBossDeath()  => _instance?._sfx.PlayOneShot(_instance._bossDeathClip,  0.75f);
    public static void PlayCollect()    => _instance?._sfx.PlayOneShot(_instance._collectClip,    0.45f);

    private static AudioClip MakeNoiseBurst(float dur, int rate, float freq, float decay, int seed)
    {
        int n = Mathf.RoundToInt(dur * rate);
        var d = new float[n];
        var r = new System.Random(seed);
        for (int i = 0; i < n; i++)
        {
            float t   = (float)i / n;
            float env = Mathf.Exp(-decay * t);
            float nz  = (float)(r.NextDouble() * 2.0 - 1.0);
            d[i] = (Mathf.Sin(freq * t * Mathf.PI * 2f) * 0.35f + nz * 0.65f) * env;
        }
        var c = AudioClip.Create("Hit", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    private static AudioClip MakeRising(float dur, int rate, float f0, float f1)
    {
        int n = Mathf.RoundToInt(dur * rate);
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            float t = (float)i / n;
            phase  += Mathf.Lerp(f0, f1, t) / rate;
            d[i]    = Mathf.Sin(phase * Mathf.PI * 2f) * Mathf.Sin(t * Mathf.PI) * 0.65f;
        }
        var c = AudioClip.Create("Collect", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    private static AudioClip MakeFalling(float dur, int rate, float f0, float f1)
    {
        int n = Mathf.RoundToInt(dur * rate);
        var d = new float[n];
        float phase = 0f;
        var   rng   = new System.Random(13);
        for (int i = 0; i < n; i++)
        {
            float t  = (float)i / n;
            float nz = (float)(rng.NextDouble() * 2.0 - 1.0);
            phase   += Mathf.Lerp(f0, f1, t) / rate;
            d[i]     = (Mathf.Sin(phase * Mathf.PI * 2f) * 0.5f + nz * 0.5f) * Mathf.Exp(-5f * t);
        }
        var c = AudioClip.Create("Death", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }

    private static AudioClip MakeDrone(int n, int rate)
    {
        var d = new float[n];
        float phase = 0f;
        for (int i = 0; i < n; i++)
        {
            phase += 55f / rate;
            d[i]   = (Mathf.Sin(phase * Mathf.PI * 2f) * 0.50f
                    + Mathf.Sin(phase * Mathf.PI * 4f) * 0.28f
                    + Mathf.Sin(phase * Mathf.PI * 6f) * 0.10f) * 0.35f;
        }
        var c = AudioClip.Create("Drone", n, 1, rate, false);
        c.SetData(d, 0);
        return c;
    }
}
