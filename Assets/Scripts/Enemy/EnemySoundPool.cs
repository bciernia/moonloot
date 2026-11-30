using UnityEngine;
using UnityEngine.Audio;

internal enum EnemySoundKind { Idle, Step, Hit, Death, Attack, Special, BossWarning }

internal sealed class EnemySoundPool
{
    private const int HordeVoices = 6;
    private readonly Voice[] _voices = new Voice[HordeVoices + 1];
    private float _nextIdle;

    private struct Voice
    {
        public AudioSource Source;
        public EnemySoundKind Kind;
        public float Started;
        public double EndsAt;
    }

    public EnemySoundPool(Transform parent, AudioMixerGroup group)
    {
        for (int i = 0; i < _voices.Length; i++)
        {
            var go = new GameObject(i == HordeVoices ? "Boss cue" : $"Enemy voice {i + 1}");
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.outputAudioMixerGroup = group;
            source.priority = i == HordeVoices ? 48 : 160;
            _voices[i].Source = source;
        }
    }

    public void Play(AudioClip clip, Vector2 origin, Vector2 listener, EnemySoundKind kind, bool boss)
    {
        if (clip == null || (kind == EnemySoundKind.Idle && Time.unscaledTime < _nextIdle))
            return;

        bool reserved = boss && (kind == EnemySoundKind.Attack || kind == EnemySoundKind.Special ||
                                 kind == EnemySoundKind.Death || kind == EnemySoundKind.BossWarning);
        var (range, gain, limit) = kind switch
        {
            EnemySoundKind.Idle => (8f, 0.45f, 1),
            EnemySoundKind.Step => (5f, 0.32f, 2),
            EnemySoundKind.Hit => (12f, 0.65f, 2),
            EnemySoundKind.Death => (15f, 0.75f, 2),
            _ => (20f, 0.9f, 3)
        };
        if (reserved) range = 30f;
        float distance = Vector2.Distance(listener, origin);
        if (distance >= range) return;

        int slot;
        if (reserved)
        {
            slot = HordeVoices;
            var current = _voices[slot];
            if (current.EndsAt > AudioSettings.dspTime && kind != EnemySoundKind.Death &&
                (current.Kind > kind || (current.Kind == kind && Time.unscaledTime - current.Started < 0.12f)))
                return;
        }
        else
        {
            slot = FindVoice(clip, kind, limit, distance, listener);
            if (slot < 0) return;
        }

        ref var voice = ref _voices[slot];
        voice.Source.Stop();
        voice.Source.transform.position = origin;
        voice.Source.clip = clip;
        voice.Source.volume = gain * (1f - distance / range);
        voice.Kind = kind;
        voice.Started = Time.unscaledTime;
        voice.EndsAt = AudioSettings.dspTime + clip.length;
        voice.Source.Play();
        if (kind == EnemySoundKind.Idle)
            _nextIdle = Time.unscaledTime + 2.5f;
    }

    private int FindVoice(AudioClip clip, EnemySoundKind kind, int limit, float distance, Vector2 listener)
    {
        int free = -1, replace = -1, farthestSame = -1, sameCount = 0;
        float farthestDistance = distance + 0.5f;
        for (int i = 0; i < HordeVoices; i++)
        {
            var voice = _voices[i];
            if (voice.EndsAt <= AudioSettings.dspTime)
            {
                free = i;
                continue;
            }
            if (voice.Source.clip == clip && voice.Kind == kind && kind != EnemySoundKind.Step &&
                Time.unscaledTime - voice.Started < 0.12f)
                return -1;

            if (voice.Kind == kind)
            {
                sameCount++;
                float otherDistance = Vector2.Distance(listener, voice.Source.transform.position);
                if (otherDistance > farthestDistance)
                {
                    farthestSame = i;
                    farthestDistance = otherDistance;
                }
            }
            else if (voice.Kind < kind && (replace < 0 || voice.Kind < _voices[replace].Kind))
                replace = i;
        }

        if (sameCount >= limit)
            return kind == EnemySoundKind.Step || kind == EnemySoundKind.Attack ? farthestSame : -1;
        return free >= 0 ? free : replace;
    }

    public void Stop()
    {
        for (int i = 0; i < _voices.Length; i++)
        {
            _voices[i].Source.Stop();
            _voices[i].Source.clip = null;
            _voices[i].EndsAt = 0;
        }
        _nextIdle = 0f;
    }
}
