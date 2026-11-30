using UnityEngine;
using UnityEngine.AI;

// Shared by enemies pursuing the same player. Even a large wave can use only two spots on each side.
internal sealed class HordeFlankApproach
{
    private static readonly HordeFlankApproach[] Slots = new HordeFlankApproach[4];
    private static Transform _trackedPlayer;
    private static float _sampleTime;
    private static Vector2 _samplePosition;
    private static Vector2 _playerVelocity;

    private int _slot = -1;
    private int _lastFrame = -1;
    private float _nextCheck;
    private float _finishAt;
    private float _centerSince;
    private Vector2 _initialHeading;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        System.Array.Clear(Slots, 0, Slots.Length);
        _trackedPlayer = null;
    }

    public bool TryPursue(NavMeshAgent agent, Transform player, int enemyCount)
    {
        float now = Time.time;
        int frame = Time.frameCount;
        if (_lastFrame < frame - 1)
        {
            Release();
            _centerSince = now;
        }
        _lastFrame = frame;

        Vector2 velocity = SampleVelocity(player, now);
        if (velocity.sqrMagnitude < 0.25f)
            return false;

        Vector2 heading = velocity.normalized;
        int budget = enemyCount / 3;
        if (_slot >= 0 && (Slots[_slot] != this || now >= _finishAt ||
                           Vector2.Dot(heading, _initialHeading) < 0.5f || !FitsBudget(budget, frame)))
            return false;

        if (now < _nextCheck)
            return _slot >= 0;

        // Different intervals keep a wave from recalculating all its approach points on the same frame.
        int seed = agent.GetInstanceID() & int.MaxValue;
        _nextCheck = now + 0.33f + (seed % 13) * 0.01f;
        Vector2 left = Vector2.Perpendicular(heading);
        float lateral = Vector2.Dot((Vector2)(agent.transform.position - player.position), left);
        int slot = _slot;
        if (slot < 0)
        {
            // Give enemies already on a side first pick. A single-file group can still split after a moment.
            if (Mathf.Abs(lateral) < 0.5f && now - _centerSince < 0.75f)
                return false;
            slot = FindSlot(lateral, seed, budget, frame);
            if (slot < 0)
                return false;
        }

        float width = slot < 2 ? 1.8f : 2.7f;
        float lead = Mathf.Clamp(velocity.magnitude * 0.3f, 0.5f, 1.5f);
        Vector2 offset = heading * lead + left * ((slot % 2 == 0) ? width : -width);
        if (!TrySetDestination(agent, player.position, offset))
            return false;

        if (_slot < 0)
        {
            _slot = slot;
            Slots[slot] = this;
            _initialHeading = heading;
            _finishAt = now + 2f;
        }
        return true;
    }

    public void Release()
    {
        if (_slot < 0)
            return;

        if (Slots[_slot] == this)
            Slots[_slot] = null;
        _slot = -1;
        // Commit to closing the distance before another sideways approach.
        _nextCheck = Time.time + 1.5f;
    }

    private static Vector2 SampleVelocity(Transform player, float now)
    {
        Vector2 position = player.position;
        float elapsed = now - _sampleTime;
        if (player != _trackedPlayer || elapsed > 0.6f)
        {
            _trackedPlayer = player;
            _samplePosition = position;
            _sampleTime = now;
            _playerVelocity = Vector2.zero;
        }
        else if (elapsed >= 0.12f)
        {
            Vector2 delta = position - _samplePosition;
            _playerVelocity = delta.sqrMagnitude < 9f ? delta / elapsed : Vector2.zero;
            _samplePosition = position;
            _sampleTime = now;
        }
        return _playerVelocity;
    }

    private bool FitsBudget(int budget, int frame)
    {
        // As enemies die, keep the inner approaches first.
        if (_slot < budget) return true;
        for (int i = 0; i < _slot; i++)
        {
            if (Slots[i] != null && Slots[i]._lastFrame >= frame - 1)
                budget--;
        }
        return budget > 0;
    }

    private static int FindSlot(float lateral, int seed, int budget, int frame)
    {
        int leftCount = 0;
        int rightCount = 0;
        for (int i = 0; i < Slots.Length; i++)
        {
            var owner = Slots[i];
            if (owner == null || owner._lastFrame < frame - 1)
            {
                Slots[i] = null;
                continue;
            }
            if (i % 2 == 0) leftCount++;
            else rightCount++;
        }

        if (leftCount + rightCount >= budget)
            return -1;

        bool preferLeft = lateral > 0f;
        if (Mathf.Abs(lateral) < 0.5f)
            preferLeft = leftCount == rightCount ? (seed % 2 == 0) : leftCount < rightCount;

        int first = preferLeft ? 0 : 1;
        if (Slots[first] == null) return first;
        return Slots[first + 2] == null ? first + 2 : -1;
    }

    private static bool TrySetDestination(NavMeshAgent agent, Vector3 playerPosition, Vector2 offset)
    {
        var filter = new NavMeshQueryFilter { agentTypeID = agent.agentTypeID, areaMask = agent.areaMask };
        if (!NavMesh.SamplePosition(playerPosition, out var center, 1.25f, filter))
            return false;

        Vector3 desired = center.position + (Vector3)offset;
        if (!NavMesh.SamplePosition(desired, out var side, 0.45f, filter) ||
            NavMesh.Raycast(center.position, side.position, out _, filter) ||
            agent.Raycast(side.position, out _))
            return false;

        // Reaching the side of the player is the cue to close in for a normal attack.
        float arrivalDistance = agent.stoppingDistance + 0.35f;
        if (Vector2.Distance(agent.transform.position, side.position) <= arrivalDistance)
            return false;
        return agent.SetDestination(side.position);
    }
}
