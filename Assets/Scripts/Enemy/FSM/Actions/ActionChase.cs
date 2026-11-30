using UnityEngine;
using UnityEngine.AI;

public class ActionChase : FSMAction
{
    private EnemyBrain _enemyBrain;
    private EnemyAnimator _enemyAnimator;
    private EnemyStatistics _enemyStatistics;
    private NavMeshAgent _navMeshAgent;
    private readonly HordeFlankApproach _flank = new HordeFlankApproach();

    private bool CanMove { get; set; }

    private void Awake()
    {
        _enemyBrain = GetComponent<EnemyBrain>();
        _enemyAnimator = GetComponent<EnemyAnimator>();
        _enemyStatistics = GetComponent<EnemyStatistics>();
        _navMeshAgent = GetComponent<NavMeshAgent>();
        _navMeshAgent.updateRotation = false;
        _navMeshAgent.updateUpAxis = false;
        CanMove = true;
    }

    public override void Act()
    {
        var target = _enemyBrain.Player;
        if (!target || !_navMeshAgent.isOnNavMesh)
        {
            _flank.Release();
            return;
        }

        if (_enemyStatistics._isRooted || DialogueManager.DialogueInProgress)
        {
            _flank.Release();
            _navMeshAgent.isStopped = true;
            _enemyAnimator?.SetIsMoving(false);
            return;
        }

        float distance = Vector3.Distance(transform.position, target.position);
        bool moving = distance > _enemyStatistics.StopRange;
        _navMeshAgent.speed = _enemyStatistics.ChaseSpeed * _enemyStatistics.MovementSpeedMultiplier;
        _navMeshAgent.isStopped = !moving;

        if (!moving || !TryFlankPlayer(target, distance))
        {
            _flank.Release();
            if (moving)
                _navMeshAgent.SetDestination(target.position);
        }

        _enemyAnimator?.SetIsMoving(moving);
        _enemyAnimator?.FlipSpriteXOff();
    }

    private bool TryFlankPlayer(Transform target, float distance)
    {
        if (_enemyStatistics.CharacterType != CharacterType.Enemy || !_enemyStatistics.IsMelee ||
            _enemyStatistics.IsElite || _enemyStatistics.IsBoss ||
            Player.Instance == null || target != Player.Instance.transform)
            return false;

        float engageDistance = Mathf.Max(_enemyStatistics.AttackRange, _enemyStatistics.StopRange) + 1.25f;
        if (distance <= engageDistance || distance > 10f)
            return false;

        int enemyCount = CombatManager.Instance != null ? CombatManager.Instance.EngagedEnemyCount : 0;
        return enemyCount >= 3 && _flank.TryPursue(_navMeshAgent, target, enemyCount);
    }

    private void OnDisable()
    {
        _flank.Release();
    }

    public void DisableMove()
    {
        CanMove = false;
    }

    public void EnableMove()
    {
        CanMove = true;
    }
}
