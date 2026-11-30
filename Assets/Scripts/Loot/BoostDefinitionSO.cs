using UnityEngine;

public enum PickupBoostKind
{
    MoveSpeed,
    AttackCooldownReduction,
    HealingPerSecond,
    Shield,
    Damage
}

[CreateAssetMenu(menuName = "Loot/Boost", fileName = "Boost_")]
public class BoostDefinitionSO : ScriptableObject
{
    public string DisplayName;
    [TextArea] public string Description;
    public Sprite Icon;
    public PickupBoostKind Kind;
    [Tooltip("Percent for damage, speed and attack cooldown, HP per second for healing, or HP absorbed for a shield.")]
    [Min(0.01f)] public float Value = 20f;
    [Min(0.01f)] public float Duration = 10f;
    [Tooltip("For Move Speed, gradually reduce the bonus to zero over its duration.")]
    public bool FadeMoveSpeed;
}
