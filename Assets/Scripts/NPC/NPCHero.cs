using UnityEngine;
using System.Collections.Generic;

[CreateAssetMenu(fileName = "NPCHero_", menuName = "Game/NPC/Hero")]
public class NPCHero : VillageNpcData
{
    [Tooltip("Stable ID used to save this hero's unlock and progression.")]
    public string HeroId;

    public string StableId => string.IsNullOrWhiteSpace(HeroId) ? name : HeroId.Trim();

    public float Strength;
    public float MaxHp;
    public float Hp;

    [Header("Starting combat stats")]
    [Tooltip("Optional starting max HP override. If zero, the profession's default is used.")]
    [Min(0f)] public float StartingMaxHp;
    [Tooltip("Optional base damage override. If zero, the profession's default is used.")]
    [Min(0f)] public float StartingBaseDamage;
    [Tooltip("Optional movement speed multiplier. If zero, the profession's default is used.")]
    [Min(0f)] public float StartingMoveSpeedMultiplier;

    [TextArea(2, 4)]
    public string Pros;

    [TextArea(2, 4)]
    public string Cons;

    [Tooltip("Outfit asset whose animator controller is used when this hero is selected.")]
    public OutfitItemSO Outfit;

    [Tooltip("Weapon equipped when this hero starts a new game.")]
    public WeaponItemSO StartingWeapon;

    [Tooltip("Optional profession skill unlocked and placed in the second skill slot when starting a new game as this hero.")]
    public Skill StartingProfessionSkill;

    [TextArea(2,4)]
    public string MenuDescription;

    [Header("Start of run dialogue")]
    [Tooltip("Optional pool of lines used when this hero enters START_MAP. Leave empty to use the built-in class-specific lines.")]
    [TextArea(2, 3)]
    public List<string> StartRunQuotes = new();

    public Sprite LargePortrait;

    [Tooltip("Visible idle artwork within the body sprite, in normalized coordinates from the bottom left. Leave empty to frame all visible renderers.")]
    public Rect MenuPreviewRect;
}
