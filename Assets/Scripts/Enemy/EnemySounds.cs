using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class EnemySounds : MonoBehaviour
{
    [SerializeField] private float _idleMinDelay = 2f;
    [SerializeField] private float _idleMaxDelay = 5f;

    private EnemyStatistics _stats;
    private EnemyBrain _brain;
    private Coroutine _idleRoutine;
    private bool _idleSoundsEnabled = true;
    private bool _dead;

    private void Awake()
    {
        _stats = GetComponent<EnemyStatistics>();
        _brain = GetComponent<EnemyBrain>();
    }

    private void OnEnable() => StartIdleSounds();

    private void OnDisable() => StopIdleSounds();

    public void Step()
    {
        var sound = SoundManager.Instance;
        var player = Player.Instance;
        if (_dead || !_idleSoundsEnabled || sound == null || player == null ||
            ((Vector2)(transform.position - player.transform.position)).sqrMagnitude >= 25f)
            return;

        sound.PlayEnemySound(sound.GetCurrentFloorClip(transform.position), transform.position, EnemySoundKind.Step, false);
    }

    public void Attack() => Play(_stats.AttackSounds, EnemySoundKind.Attack);

    public void Hit() => Play(_stats.DmgSounds, EnemySoundKind.Hit);

    public void Die()
    {
        Play(_stats.DeathSounds, EnemySoundKind.Death);
        _dead = true;
        StopIdleSounds();
    }

    internal void WarnOfBossAttack() => Play(_stats.AttackSounds, EnemySoundKind.BossWarning);

    private void Play(List<AudioClip> clips, EnemySoundKind kind)
    {
        if (_dead || !_idleSoundsEnabled || clips == null || clips.Count == 0) return;
        var clip = clips[Random.Range(0, clips.Count)];
        SoundManager.Instance?.PlayEnemySound(clip, transform.position, kind, _stats.IsBoss);
    }

    public void SetIdleSoundsEnabled(bool enabled)
    {
        _idleSoundsEnabled = enabled;
        if (enabled) StartIdleSounds();
        else StopIdleSounds();
    }

    private void StartIdleSounds()
    {
        if (isActiveAndEnabled && _idleSoundsEnabled && !_dead && _idleRoutine == null)
            _idleRoutine = StartCoroutine(IdleSoundRoutine());
    }

    private void StopIdleSounds()
    {
        if (_idleRoutine == null) return;
        StopCoroutine(_idleRoutine);
        _idleRoutine = null;
    }

    private IEnumerator IdleSoundRoutine()
    {
        while (true)
        {
            yield return new WaitForSeconds(Random.Range(_idleMinDelay, _idleMaxDelay));
            if (_brain == null || (_brain.Player == null && _brain.CurrentState?.ID != "Chase" &&
                                   _brain.CurrentState?.ID != "Attack"))
                Play(_stats.IdleSounds, EnemySoundKind.Idle);
        }
    }
}
