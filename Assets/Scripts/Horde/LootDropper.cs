using UnityEngine;

public class LootDropper : MonoBehaviour
{
    [SerializeField]
    private ItemPoolSO itemPool;

    [SerializeField]
    private int itemCount = 3;

    [SerializeField]
    private float dropRadius = 1f;

    [SerializeField]
    private float minDistanceBetweenDrops = 0.3f;

    [SerializeField]
    private int maxAttempts = 10;

    [SerializeField]
    private LayerMask dropItemMask;

    [Header("Bonus drops")]
    [SerializeField] private GameObject potion;
    [SerializeField] private GameObject coin;
    [SerializeField] private Vector2Int coinRange = new(4, 7);
    [SerializeField] private GameObject[] equipment;
    [SerializeField] private GameObject crystal;

    public void DropItems()
    {
        if (coin != null)
        {
            int coins = Random.Range(coinRange.x, coinRange.y + 1);
            for (int i = 0; i < coins; i++) SpawnItem(coin);
        }
        if (potion != null) SpawnItem(potion);
        if (equipment != null && equipment.Length > 0)
        {
            SpawnItem(equipment[Random.Range(0, equipment.Length)]);
            if (crystal != null && Random.value < 0.25f)
            {
                int amount = Random.Range(2, 4);
                for (int i = 0; i < amount; i++) SpawnItem(crystal);
            }
        }

        if (itemPool == null)
            return;

        for (var i = 0; i < itemCount; i++)
        {
            var prefab =
                itemPool.GetRandomItem(HordeManager.Instance.GetCurrentHordeNumber());

            if (prefab == null)
                continue;

            SpawnItem(prefab);
        }
    }
    
    private void SpawnItem(GameObject prefab)
    {
        var dropPosition =
            FindFreeDropPosition();

        var drop = Instantiate(
            prefab,
            transform.position,
            Quaternion.identity);

        var mover =
            drop.GetComponent<LootDropMover>();

        if (mover != null)
        {
            mover.MoveToPosition(
                dropPosition,
                Random.Range(0.25f, 0.5f));
        }
        else
        {
            drop.transform.position =
                dropPosition;
        }
    }

    private Vector3 FindFreeDropPosition()
    {
        for (var attempt = 0; attempt < maxAttempts; attempt++)
        {
            var randomOffset =
                Random.insideUnitCircle * dropRadius;

            var testPos =
                transform.position +
                new Vector3(
                    randomOffset.x,
                    randomOffset.y,
                    0f);

            var hit =
                Physics2D.OverlapCircle(
                    testPos,
                    minDistanceBetweenDrops,
                    dropItemMask);

            if (hit == null)
                return testPos;
        }

        return transform.position;
    }
}