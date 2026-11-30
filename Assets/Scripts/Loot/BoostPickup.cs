using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public class BoostPickup : MonoBehaviour
{
    private static readonly HashSet<BoostPickup> availablePickups = new();

    [SerializeField] private BoostDefinitionSO definition;
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private ParticleSystem pickupParticles;
    [SerializeField, Min(0f)] private float bobHeight = 0.12f;
    [SerializeField, Min(0f)] private float bobSpeed = 3f;

    private Vector3 restPosition;
    private bool collected;

    private void OnEnable()
    {
        if (!collected && definition != null)
            availablePickups.Add(this);
    }

    private void OnDisable() => availablePickups.Remove(this);

    public static int CountAvailableInScene(Scene scene, PickupBoostKind? kind = null)
    {
        var count = 0;
        foreach (var pickup in availablePickups)
            if (pickup.gameObject.scene == scene && (!kind.HasValue || pickup.definition.Kind == kind.Value))
                count++;
        return count;
    }

    public bool CanDropInScene(Scene scene, int limitPerKind) =>
        definition != null && CountAvailableInScene(scene, definition.Kind) < limitPerKind;

    private void Awake()
    {
        if (visual != null)
        {
            restPosition = visual.transform.localPosition;
            if (definition != null)
                visual.sprite = definition.Icon;
        }
    }

    private void LateUpdate()
    {
        if (visual != null && visual.transform != transform)
            visual.transform.localPosition = restPosition + Vector3.up * (Mathf.Sin(Time.time * bobSpeed) * bobHeight);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || !other.CompareTag("Player"))
            return;

        var player = other.GetComponentInParent<Player>();
        if (player == null || !player.Boosts.TryApply(definition))
            return;

        collected = true;
        availablePickups.Remove(this);
        if (FloatingTextManager.Instance != null)
            FloatingTextManager.Instance.ShowBoostText(definition.Kind, player.transform);

        if (pickupParticles != null)
        {
            var position = visual != null ? visual.transform.position : transform.position;
            var particles = Instantiate(pickupParticles, position, Quaternion.identity);
            particles.Play();
            Destroy(particles.gameObject, particles.main.duration + particles.main.startLifetime.constantMax);
        }

        if (SoundManager.Instance != null)
            SoundManager.Instance.PlayPickUpSFX();
        Destroy(gameObject);
    }
}
