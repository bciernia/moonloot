using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

public class PlayerMovement : MonoBehaviour
{
    [Header("Configuration")] [SerializeField]
    private float speed;

    private PlayerInput _playerInput;
    private Rigidbody2D _rb2D;
    private Player _player;
    private Vector2 _moveDirection;
    private PlayerAnimations _playerAnimations;

    [SerializeField] private PlayerAim playerAim;

    [SerializeField] private float worldMapSpeedMultiplier = 0.4f;
    private float _currentSpeedMultiplier = 1f;
    private float _attackSpeedMultiplier = 1f;
    private float _contactSpeedMultiplier = 1f;
    private float _effectSpeedMultiplier = 1f;
    private float _heroSpeedMultiplier = 1f;

    [SerializeField] private float enemyContactRadius = 0.8f;
    private readonly Collider2D[] _enemyBuffer = new Collider2D[32];
    [SerializeField] private LayerMask enemyLayer;
    private int _enemyContactCount;
    public float BaseSpeed => speed;
    public float HeroSpeedMultiplier => _heroSpeedMultiplier;
    
    private void Awake()
    {
        _player = GetComponent<Player>();
        _playerInput = GetComponent<PlayerInput>();
        _rb2D = GetComponent<Rigidbody2D>();
        _playerAnimations = GetComponent<PlayerAnimations>();
    }

    private void Update()
    {
        ReadMovement();
        ReadAim();
        CheckEnemyContact();
    }

    private void FixedUpdate()
    {
        Move();
    }
    
    private void Move()
    {
        if (_player.PlayerStats.HP <= 0) return;

        var newPosition = CalculatedPosition();
        _rb2D.MovePosition(newPosition);
    }
    
    private Vector2 CalculatedPosition()
    {
        var bonusMultiplier = _player.PlayerStats.GetMoveSpeedMultiplier();
        
        var finalMultiplier =
            _heroSpeedMultiplier *
            _currentSpeedMultiplier *
            _attackSpeedMultiplier *
            _contactSpeedMultiplier *
            _effectSpeedMultiplier *
            bonusMultiplier;
        
        return _rb2D.position +
               _moveDirection * (speed * finalMultiplier * Time.fixedDeltaTime);
    }

    public void ApplySpeedMultiplier(float multiplier, float duration)
    {
        StartCoroutine(SpeedMultiplierCoroutine(multiplier, duration));
    }

    private IEnumerator SpeedMultiplierCoroutine(float multiplier, float duration)
    {
        _currentSpeedMultiplier *= multiplier;

        yield return new WaitForSeconds(duration);

        _currentSpeedMultiplier /= multiplier;
    }

    public void ApplyDash(float dashAmount, float duration)
    {
        if (_moveDirection == Vector2.zero) return;
        StartCoroutine(DashCoroutine(dashAmount, duration));
    }

    private IEnumerator DashCoroutine(float dashAmount, float duration)
    {
        var originalSpeed = speed;
        speed += dashAmount;

        yield return new WaitForSeconds(duration);

        speed = originalSpeed;
    }
    
    public void EnterEnemyContact()
    {
        _enemyContactCount++;
        Debug.Log(_enemyContactCount);

        _contactSpeedMultiplier = 0.5f;
    }

    public void ExitEnemyContact()
    {
        _enemyContactCount--;

        if (_enemyContactCount <= 0)
        {
            _enemyContactCount = 0;
            _contactSpeedMultiplier = 1f;
        }
    }
    
    public void SetEffectSpeedMultiplier(float multiplier)
    {
        _effectSpeedMultiplier = multiplier;
    }
    
    public void ResetTemporaryMovementModifiers()
    {
        _enemyContactCount = 0;

        _contactSpeedMultiplier = 1f;
        _attackSpeedMultiplier = 1f;
        _effectSpeedMultiplier = 1f;
    }
    
    // private IEnumerator DashCoroutine(float dashAmount, float duration)
    // {
    //     var originalSpeed = speed;
    //     speed += dashAmount;
    //
    //     yield return new WaitForSeconds(duration);
    //
    //     speed = originalSpeed;
    // }

    private void ReadMovement()
    {
        _moveDirection = _playerInput.actions["Move"].ReadValue<Vector2>().normalized;

        if (_moveDirection == Vector2.zero)
        {
            _playerAnimations.SetIsMovingAnimation(false);
            return;
        }
        
        _playerAnimations.SetIsMovingAnimation(true);
        _playerAnimations.SetMoveAnimation(_moveDirection);
        
        CombatStatsManager.Instance.UpdateDistance(transform);
    }
    
    private void ReadAim()
    {

        if (SettingsManager.Instance.AimMode == AimMode.Keyboard || Mouse.current == null)
        {
            ReadKeyboardAim();
        }
        else
        {
            ReadMouseAim();
        }
    }

    private void ReadKeyboardAim()
    {
        var aimDirection =
            _playerInput.actions["Aim"]
                .ReadValue<Vector2>()
                .normalized;

        playerAim?.UpdateAim(aimDirection);
    }
    
    private void ReadMouseAim()
    {
        var aimCamera = Camera.main;
        if (aimCamera == null)
            return;

        var mousePos = Mouse.current.position.ReadValue();
        var worldMousePos = aimCamera.ScreenToWorldPoint(mousePos);
        worldMousePos.z = 0;

        var aimDirection =
            ((Vector2)worldMousePos - (Vector2)transform.position).normalized;

        playerAim?.UpdateAim(aimDirection);
    }

    private void OnGameModeChanged(GameMode mode)
    {
        switch (mode)
        {
            case GameMode.WorldMap:
                _currentSpeedMultiplier = worldMapSpeedMultiplier;
                break;

            case GameMode.Location:
                _currentSpeedMultiplier = 1f;
                break;
        }
    }

    public float GetFinalSpeed()
    {
        var baseMultiplier = _player.PlayerStats.GetMoveSpeedMultiplier();
        var currentMultiplier = _currentSpeedMultiplier <= 0 ? 1f : _currentSpeedMultiplier;

        return speed * _heroSpeedMultiplier * currentMultiplier * baseMultiplier;
    }

    public void SetHeroSpeedMultiplier(float multiplier)
    {
        _heroSpeedMultiplier = multiplier > 0f ? multiplier : 1f;
    }
    
    public void SetAttackSlow(bool enabled)
    {
        _attackSpeedMultiplier =
            enabled ? 0.8f : 1f;
    }
    
    private void CheckEnemyContact()
    {
        var count = Physics2D.OverlapCircleNonAlloc(
            transform.position,
            enemyContactRadius,
            _enemyBuffer,
            enemyLayer);

        var hasEnemyNearby = false;

        for (var i = 0; i < count; i++)
        {
            var enemy =
                _enemyBuffer[i].GetComponent<EnemyStatistics>();

            if (enemy == null)
                continue;

            hasEnemyNearby = true;
            break;
        }

        _contactSpeedMultiplier =
            hasEnemyNearby
                ? 0.75f
                : 1f;
    }
    
    private void OnEnable()
    {
#pragma warning disable UDR0005
        GameManager.OnGameModeChanged += OnGameModeChanged;
#pragma warning restore UDR0005
    }

    private void OnDisable()
    {
        GameManager.OnGameModeChanged -= OnGameModeChanged;
    }
}
