using UnityEngine;

public class Projectile : MonoBehaviour
{
    [SerializeField] private GameObject bloodParticle;
    
    public Vector3 Direction { get; set; }
    public float Damage { get; set; }
    public GameObject Shooter { get; set; }
    public bool IsEnemy { get; set; }
    
    public ProjectileSO ProjectileSo;

    private Vector3 _startPosition;
    private float _maxDistanceSqr;
    
    [SerializeField] private float bounceRange = 20f;
    [SerializeField] private float damageVariancePercent = 0.1f;
    
    private int _remainingBounces;
    private GameObject _lastHitTarget;
    
    
    private void Start()
    {
        _startPosition = transform.position;

        if (ProjectileSo != null)
        {
            _maxDistanceSqr = ProjectileSo.MaxDistance * ProjectileSo.MaxDistance;

            if (ProjectileSo.CanBounce)
                _remainingBounces = ProjectileSo.BounceNumber;
        }

        if (Shooter != null)
        {
            var shooterCollider = Shooter.GetComponent<Collider2D>();
            if (shooterCollider != null)
            {
                Physics2D.IgnoreCollision(GetComponent<Collider2D>(), shooterCollider, true);
            }

            if (Shooter.CompareTag("Player"))
            {
                Damage = Shooter.GetComponent<Player>().PlayerAttack.GetPlayerDamage();
            }
            else
            {
                var baseDamage =
                    Shooter.GetComponent<EnemyStatistics>()?.BasicAttackDamage
                    ?? ProjectileSo.Damage;

                Damage = GetRandomizedDamage(baseDamage);
            }

            if (Damage == 0)
            {
                Damage = GetRandomizedDamage(ProjectileSo.Damage);
            }
        }
    }
    
    private void Update()
    {
        transform.Translate(Direction * (ProjectileSo.Speed * Time.deltaTime));

        if (ProjectileSo == null || !(ProjectileSo.MaxDistance > 0f)) return;
        
        var distanceSqr = (transform.position - _startPosition).sqrMagnitude;

        if (distanceSqr >= _maxDistanceSqr)
        {
            Destroy(gameObject);
        }
    }
    
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.gameObject == Shooter ||
            other.gameObject.CompareTag("CameraBound") ||
            other.gameObject.CompareTag("CameraBoundQuest") ||
            other.gameObject.CompareTag("NPC") ||
            other.gameObject.CompareTag("DroppedItem") ||
            other.gameObject.CompareTag("Roof") || 
            other.gameObject.CompareTag("InvisibleWall"))
            return;

        if (other.gameObject == _lastHitTarget)
            return;

        if (IsEnemy)
            SoundManager.Instance?.PlayEnemyImpact(ProjectileSo.HitSound, transform.position);
        else
            SoundManager.Instance.PlaySound(ProjectileSo.HitSound);

        other.GetComponent<IDamageable>()?.TakeDamage(Mathf.Round(Damage), Shooter.transform);
        other.GetComponent<KnockBack>()?.GetKnockedBack(transform, ProjectileSo.KnockBackThrust);

        if (Shooter.CompareTag("Player"))
            CombatStatsManager.Instance.DamageDealt += Damage;

        if (ProjectileSo.Effect)
            ProjectileSo.Effect.Apply(other.gameObject, null, ProjectileSo.EffectChance);

        if (bloodParticle != null && other.gameObject.CompareTag("Enemy"))
        {
            var blood = Instantiate(bloodParticle, other.transform.position, Quaternion.identity);
            blood.GetComponent<BloodParticle>()?.SpawnBlood(other.transform.position, transform.position);
        }

        _lastHitTarget = other.gameObject;

        if (ProjectileSo.CanBounce && _remainingBounces > 0)
        {
            var nextTarget = FindNextTarget(_lastHitTarget);

            if (nextTarget == null)
            {
                SpawnImpact();
                Destroy(gameObject);
                return;
            }

            _remainingBounces--;

            Direction = (nextTarget.transform.position - transform.position).normalized;

            transform.position += Direction * 0.2f;

            return;
        }

        SpawnImpact();
        Destroy(gameObject);
    }
    
    private float GetRandomizedDamage(float baseDamage)
    {
        var minDamage =
            baseDamage * (1f - damageVariancePercent);

        var maxDamage =
            baseDamage * (1f + damageVariancePercent);

        return Mathf.Round(RNGManager.Instance.GetRandomFloat(minDamage, maxDamage));
    }
    
    private void SpawnImpact()
    {
        if (ProjectileSo == null)
            return;

        if (ProjectileSo.ImpactPrefab == null)
            return;

        Instantiate(
            ProjectileSo.ImpactPrefab,
            transform.position,
            transform.rotation);
    }
    
    private GameObject FindNextTarget(GameObject currentTarget)
    {
        var allEnemies = FindObjectsOfType<EnemyStatistics>();

        var closestDist = float.MaxValue;
        GameObject closest = null;

        foreach (var enemy in allEnemies)
        {
            if (!enemy.IsAlive)
                continue;

            var go = enemy.gameObject;

            if (go == currentTarget)
                continue;

            var dist = (go.transform.position - transform.position).sqrMagnitude;

            if (dist < closestDist)
            {
                closestDist = dist;
                closest = go;
            }
        }

        return closest;
    }
}

