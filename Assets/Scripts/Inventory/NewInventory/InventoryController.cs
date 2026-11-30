using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Inventory.NewInventory.Model;
using UnityEngine;

public class InventoryController : Singleton<InventoryController>, ISaveable
{
    private static bool _resetCrystalBalancesOnStart;

    [SerializeField] private UIInventoryPage inventoryUI;
    [SerializeField] public InventorySO inventoryData;
    public List<InventoryItem> initialItems = new List<InventoryItem>();
    [SerializeField] private AudioClip audioClip;
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private EquippedItemsManager equippedItemsManager;
    [SerializeField] private EquippedItemsManagerSO equippedItemsManagerSo;
    [Header("Currency items")]
    [SerializeField] private ItemSO aullaCrystalItem;
    [SerializeField] private ItemSO aullaKnowledgeItem;
    [SerializeField] private ItemSO udrosCrystalItem;

    public ItemSO AullaCrystalItem => aullaCrystalItem;
    public ItemSO UdrosCrystalItem => udrosCrystalItem;
    
    public Action OnInventoryChanged;
    
    private void Start()
    {
        if (_resetCrystalBalancesOnStart)
        {
            ResetCrystalBalances();
            _resetCrystalBalancesOnStart = false;
        }

        PrepareUI();
        PrepareInventoryData();
        inventoryData.Lunar = 50;
        inventoryUI.UpdateGoldAmount(inventoryData.Lunar);
        UpdateCrystalAmountsUI();
    }
    
    
    private void ChangeGoldAmount(GoldItemSO gold)
    {
        ChangeGoldAmount(gold.Amount);
    }

    public bool ChangeGoldAmount(int goldAmount) => ChangeGoldAmount(goldAmount, Mathf.Max(0, goldAmount));

    public void ClaimNightGold(int reward, int goldFromKills)
    {
        // Kill gold already counted when the enemy died, including in an unfinished night.
        ChangeGoldAmount(reward + goldFromKills, reward);
    }

    private bool ChangeGoldAmount(int goldAmount, int earned)
    {
        if (goldAmount * -1 > inventoryData.Lunar)
        {
            Debug.Log("you don't have enough money");
            return false;
        }
        
        inventoryData.Lunar += goldAmount;
        if (CombatStatsManager.Instance != null)
            CombatStatsManager.Instance.Run.Gold += earned;

        inventoryUI.UpdateGoldAmount(inventoryData.Lunar);

        return true;
    }

    public bool HasPlayerEnoughGold(int amount) => inventoryData.Lunar >= amount;
    
    public int AddItem(InventoryItem item)
    {
        if (item.IsEmpty || item.quantity <= 0)
            return item.quantity;

        var crystalCurrency = GetCrystalCurrency(item.item);
        if (crystalCurrency != CrystalCurrency.None)
        {
            ChangeCrystalAmount(crystalCurrency, item.quantity);
            if (CombatStatsManager.Instance != null)
            {
                if (crystalCurrency == CrystalCurrency.Aulla)
                    CombatStatsManager.Instance.Run.Aulla += item.quantity;
                else
                    CombatStatsManager.Instance.Run.Udros += item.quantity;
            }
            return 0;
        }

        if (item.item is GoldItemSO _)
        {
            return ChangeGoldAmount(item.quantity) ? 0 : item.quantity;
        }

        var remaining = item.quantity;
        if (item.item.IsStackable)
        {
            remaining = inventoryData.AddToExistingStacks(item.item, remaining);
            remaining = AddToQuickSlotStacks(item.item, remaining);
        }

        if (remaining > 0)
            remaining = inventoryData.AddItem(item.item, remaining, item.itemState);
        
        OnInventoryChanged?.Invoke();
        return remaining;
    }

    public bool CanAddItem(ItemSO item, int quantity)
    {
        if (item == null || quantity <= 0)
            return false;

        if (GetCrystalCurrency(item) != CrystalCurrency.None)
            return true;

        if (item is GoldItemSO)
            return true;

        if (!item.IsStackable)
            return inventoryData.inventoryItems.Count(i => i.IsEmpty) >= quantity;

        long availableSpace = 0;

        foreach (var inventoryItem in inventoryData.inventoryItems)
        {
            if (inventoryItem.IsEmpty)
            {
                availableSpace += item.MaxStackSize;
                continue;
            }

            if (inventoryItem.item.Id == item.Id)
            {
                availableSpace += Mathf.Max(
                    0,
                    inventoryItem.item.MaxStackSize - inventoryItem.quantity);
            }
        }

        if (item.ItemType == ItemType.Edible && equippedItemsManager != null)
        {
            for (var slotIndex = 5; slotIndex <= 6; slotIndex++)
            {
                if (slotIndex >= equippedItemsManager.EquippedItems.Count)
                    continue;

                var quickItem = equippedItemsManager.EquippedItems[slotIndex];
                if (!quickItem.IsEmpty && quickItem.item.Id == item.Id)
                {
                    availableSpace += Mathf.Max(
                        0,
                        quickItem.item.MaxStackSize - quickItem.quantity);
                }
            }
        }

        return availableSpace >= quantity;
    }

    private int AddToQuickSlotStacks(ItemSO item, int quantity)
    {
        if (quantity <= 0 || !item.IsStackable ||
            item.ItemType != ItemType.Edible || equippedItemsManager == null)
            return quantity;

        var addedAny = false;
        for (var slotIndex = 5; slotIndex <= 6 && quantity > 0; slotIndex++)
        {
            if (slotIndex >= equippedItemsManager.EquippedItems.Count)
                continue;

            var quickItem = equippedItemsManager.EquippedItems[slotIndex];
            if (quickItem.IsEmpty || quickItem.item.Id != item.Id)
                continue;

            var roomInStack = Mathf.Max(
                0,
                quickItem.item.MaxStackSize - quickItem.quantity);
            var amountToAdd = Mathf.Min(quantity, roomInStack);
            if (amountToAdd <= 0)
                continue;

            equippedItemsManager.EquippedItems[slotIndex] =
                quickItem.ChangeQuantity(quickItem.quantity + amountToAdd);
            quantity -= amountToAdd;
            addedAny = true;
        }

        if (addedAny)
            RefreshQuickSlotUI();

        return quantity;
    }

    private void RefreshQuickSlotUI()
    {
        if (equippedItemsManager != null)
            equippedItemsManager.InitializeEquippedSlots();

        if (QuickItemManager.Instance != null)
            QuickItemManager.Instance.RefreshUI();

        if (SkillsManager.Instance != null)
            SkillsManager.Instance.RefreshSlotUI();
    }

    public void PrepareSellerInventoryData(InventoryRuntime sellerInventory)
    {
        UpdateSellerInventoryUI(sellerInventory.GetCurrentInventoryState());
        sellerInventory.OnInventoryUpdated += UpdateSellerInventoryUI;
    }   
    
    private void PrepareInventoryData()
    {
        inventoryData.Initialize();
        inventoryData.OnInventoryUpdated += UpdateInventoryUI;
        foreach (var item in initialItems)
        {
            if(item.IsEmpty) continue;
            
            AddItem(item);
        }

        OnInventoryChanged?.Invoke();
    }

    private void UpdateSellerInventoryUI(Dictionary<int, InventoryItem> inventoryState)
    {
        ShopManager.Instance.ResetAllData();
        foreach (var item in inventoryState)
        {
            ShopManager.Instance.UpdateData(item.Key, item.Value.item.Image, item.Value.quantity);
        }
        ShopManager.Instance.inventoryPage.UpdateSellerGoldAmount(ShopManager.Instance.SellerInventory.Lunar);
    }
    
    private void UpdateInventoryUI(Dictionary<int, InventoryItem> inventoryState)
    {
        inventoryUI.ResetAllData();
        foreach (var item in inventoryState)
        {
            inventoryUI.UpdateData(item.Key, item.Value.item.Image, item.Value.quantity);
        }
        inventoryUI.UpdateGoldAmount(inventoryData.Lunar);
        UpdateCrystalAmountsUI();
    }

    private void PrepareUI()
    {
        inventoryUI.InitializeInventoryUI(inventoryData.Size);
        inventoryUI.OnDescriptionRequested += HandleDescriptionRequest;
        inventoryUI.OnSwapItems += HandleSwapItems;
        inventoryUI.OnStartDragging += HandleDragging;
        inventoryUI.OnItemActionRequested += HandleItemActionRequest;
    }

    public void HandleItemActionRequest(int itemIndex)
    {
        var inventoryItem = inventoryData.GetItemAt(itemIndex);
        
        if (inventoryItem.IsEmpty) return;

        var itemAction = inventoryItem.item as IItemAction;
        if (itemAction != null)
        {
            inventoryUI.ShowItemAction(itemIndex);
            inventoryUI.AddAction(itemAction.ActionName, () => PerformAction(itemIndex));
        }

        var destroyableItem = inventoryItem.item as IDestroyableItem;
        if (destroyableItem != null)
        {
            inventoryUI.AddAction(LocalizationManager.Instance?.Translate("Drop one") ?? "Drop one", () => DropItem(itemIndex, 1));
            inventoryUI.AddAction(LocalizationManager.Instance?.Translate("Drop all") ?? "Drop all", () => DropItem(itemIndex, inventoryItem.quantity));
        }
    }
    
    public bool RemoveItem(
        InventoryItem item,
        int quantity)
    {
        for (var i = 0; i < inventoryData.inventoryItems.Count; i++)
        {
            var inventoryItem =
                inventoryData.inventoryItems[i];

            if (inventoryItem.IsEmpty)
                continue;

            if (inventoryItem.item.Name != item.item.Name)
                continue;

            inventoryData.RemoveItem(i, quantity);

            OnInventoryChanged?.Invoke();

            return true;
        }

        return false;
    }

    public bool TrySellEquippedWeapon()
    {
        if (equippedItemsManager == null || ShopManager.Instance == null ||
            equippedItemsManager.EquippedItems == null ||
            equippedItemsManager.EquippedItems.Count == 0)
            return false;

        var equippedWeapon = equippedItemsManager.EquippedItems[0];
        if (equippedWeapon.IsEmpty || equippedWeapon.item is not WeaponItemSO weapon ||
            weapon.Name == "Fists")
            return false;

        if (!ShopManager.Instance.TrySellEquippedItem(equippedWeapon))
            return false;

        weapon.UnequipWeapon(gameObject);
        equippedItemsManager.InitializeEquippedSlots();
        return true;
    }

    public void DropItem(int itemIndex, int quantity)
    {
        var itemToDrop = inventoryData.GetItemAt(itemIndex).item.ItemToDrop;
        inventoryData.RemoveItem(itemIndex, quantity);
        OnInventoryChanged?.Invoke();
        inventoryUI.ResetSelection();
        if(audioSource) audioSource.PlayOneShot(audioClip);
        var playerTransform = GameObject.FindWithTag("Player").GetComponent<Transform>();
        if (itemToDrop && playerTransform)
        {
            for (var i = 0; i < quantity; i++)
            {
                Instantiate(itemToDrop, playerTransform.position, Quaternion.identity);
            }
        }
    }

    public void PerformAction(int itemIndex, string slotName = "")
    {
        var inventoryItem = inventoryData.GetItemAt(itemIndex);
        var isActionPerformed = false;
        
        if (inventoryItem.IsEmpty) return;

        var itemAction = inventoryItem.item as IItemAction;
        if (itemAction != null)
        {
            isActionPerformed = itemAction.PerformAction(gameObject, inventoryItem, false, slotName);
        }

        if (!isActionPerformed) return;
        
        var destroyableItem = inventoryItem.item as IDestroyableItem;
        if (destroyableItem != null)
        {
            inventoryData.RemoveItem(itemIndex, inventoryItem.quantity);
            if(audioSource) audioSource.PlayOneShot(itemAction.actionSfx);
            if(inventoryData.GetItemAt(itemIndex).IsEmpty) inventoryUI.ResetSelection();
            OnInventoryChanged?.Invoke();
        }
    }

    public void HandleDragging(int itemIndex, bool isPlayerItem, string inventoryItemUiName = "")
    {
        InventoryItem item;

        if (itemIndex == -1)
        {
            switch (inventoryItemUiName)
            {
                case "WeaponUI":
                    item = equippedItemsManager.EquippedItems[0];
                    break;
                case "ArmorUI":
                    item = equippedItemsManager.EquippedItems[1];
                    break;
                case "OutfitUI":
                    item = equippedItemsManager.EquippedItems[2];
                    break;
                case "HelmetUI":
                    item = equippedItemsManager.EquippedItems[3];
                    break;
                case "ShoesUI":
                    item = equippedItemsManager.EquippedItems[4];
                    break;
                case "QuickSlot1":
                    item = equippedItemsManager.EquippedItems[5];
                    break;
                case "QuickSlot2":
                    item = equippedItemsManager.EquippedItems[6];
                    break;
                default:
                    throw new ArgumentException("Nie znaleziono przedmiotu do przeciągnięcia");
            }
            
        }
        else if (isPlayerItem)
        {
            item = inventoryData.GetItemAt(itemIndex);
        }
        else
        {
            item = ShopManager.Instance.SellerInventory.GetItemAt(itemIndex);
        }
        
        if (item.IsEmpty) return;

        inventoryUI.CreateDraggedItem(item.item.Image, item.quantity);
    }

    private void HandleSwapItems(int itemIndex_1, int itemIndex_2, string inventoryUiName)
    {
        if (itemIndex_1 == -1 || itemIndex_2 == -1)
        {
            var inventoryItem = inventoryData.GetItemAt(itemIndex_2);
            if (inventoryItem.IsEmpty)
            {
                InventoryItem item;
                
                switch (inventoryUiName)
                {
                    case "WeaponUI":
                        item = equippedItemsManager.EquippedItems[0];
                
                        //TODO zmienić na typ, żeby nie porównywać po nazwie
                        if (item.IsEmpty || item.item.Name == "Fists" ||
                            !CanReturnEquippedItem(item)) return;
                
                        equippedItemsManager.EquippedItems[0] = InventoryItem.GetEmptyItem();
                        equippedItemsManager.SetItemAsEquipped(equippedItemsManager.EquippedItems[0].item, ItemType.Weapon,1 ,0);
                
                        var weaponItemSo = (WeaponItemSO)item.item;
                        weaponItemSo.UnequipWeapon(gameObject);
                        AddItem(item);
                        break;
                    
                    case "ArmorUI":
                        item = equippedItemsManager.EquippedItems[1];
                        if (item.IsEmpty || !CanReturnEquippedItem(item)) return;
                
                        equippedItemsManager.EquippedItems[1] = InventoryItem.GetEmptyItem();
                        equippedItemsManager.SetItemAsEquipped(equippedItemsManager.EquippedItems[1].item, ItemType.Armor,1 ,1);
                
                        var armorItemSo = (ArmorItemSO)item.item;
                        armorItemSo.Unequip(gameObject);
                        AddItem(item);
                        break;
                    
                    case "OutfitUI":
                        item = equippedItemsManager.EquippedItems[2];
                        if (item.IsEmpty || !CanReturnEquippedItem(item)) return;
                
                        equippedItemsManager.EquippedItems[2] = InventoryItem.GetEmptyItem();
                        equippedItemsManager.SetItemAsEquipped(equippedItemsManager.EquippedItems[2].item, ItemType.Outfit,1 ,2);
                
                        var outfitItemSo = (OutfitItemSO)item.item;
                        outfitItemSo.UnequipOutfit(gameObject);
                        AddItem(item);
                        
                        break;
                    case "HelmetUI":
                        item = equippedItemsManager.EquippedItems[3];
                        if (item.IsEmpty || !CanReturnEquippedItem(item)) return;
                        
                        equippedItemsManager.EquippedItems[3] = InventoryItem.GetEmptyItem();
                        equippedItemsManager.SetItemAsEquipped(equippedItemsManager.EquippedItems[3].item, ItemType.Helmet,1 ,3);
                
                        var helmetItemSo = (HelmetItemSO)item.item;
                        helmetItemSo.Unequip(gameObject);
                        AddItem(item);
                        
                        break;
                    case "ShoesUI":
                        item = equippedItemsManager.EquippedItems[4];
                        if (item.IsEmpty || !CanReturnEquippedItem(item)) return;
                        
                        equippedItemsManager.EquippedItems[4] = InventoryItem.GetEmptyItem();
                        equippedItemsManager.SetItemAsEquipped(equippedItemsManager.EquippedItems[4].item, ItemType.Shoes,1 ,4);
                
                        var shoesItemSo = (ShoesItemSO)item.item;
                        shoesItemSo.Unequip(gameObject);
                        AddItem(item);
                        
                        break;                    
                    case "QuickSlot1":
                        if (!TryReturnQuickSlotToInventory(5)) return;
                        break;          
                    case "QuickSlot2":
                        if (!TryReturnQuickSlotToInventory(6)) return;
                        break;
                    default:
                        throw new ArgumentException("Nie znaleziono przedmiotu do zamiany");
                }
            }
            else
            {
                
                var item = inventoryData.GetItemAt(itemIndex_2);

                if (item.item.ItemType == ItemType.Edible)
                {
                    var amountMoved = EquipToQuickSlot(item, inventoryUiName);
                    if (amountMoved > 0)
                        inventoryData.RemoveItem(itemIndex_2, amountMoved);
                    return;
                }

                PerformAction(itemIndex_2);
            }            
        }
        
        inventoryData.SwapItems(itemIndex_1, itemIndex_2);
    }
    
    private int EquipToQuickSlot(InventoryItem newItem, string slotName)
    {
        var slotIndex = slotName == "QuickSlot1" ? 5 : 6;
        var equipped = equippedItemsManager.EquippedItems[slotIndex];

        if (!equipped.IsEmpty && equipped.item.Id == newItem.item.Id &&
            equipped.item.IsStackable)
        {
            var roomInStack = Mathf.Max(
                0,
                equipped.item.MaxStackSize - equipped.quantity);
            var amountToAdd = Mathf.Min(newItem.quantity, roomInStack);
            if (amountToAdd <= 0)
                return 0;

            equippedItemsManager.EquippedItems[slotIndex] =
                equipped.ChangeQuantity(equipped.quantity + amountToAdd);
            RefreshQuickSlotUI();
            return amountToAdd;
        }

        if (!equipped.IsEmpty)
        {
            equippedItemsManager.EquippedItems[slotIndex] = InventoryItem.GetEmptyItem();

            if (!CanAddItem(equipped.item, equipped.quantity))
            {
                equippedItemsManager.EquippedItems[slotIndex] = equipped;
                FloatingTextManager.Instance.ShowWarningText(
                    "No room for the item currently in that quick slot",
                    transform);
                return 0;
            }

            var remaining = AddItem(equipped);
            if (remaining > 0)
            {
                Debug.LogError($"Could not return all {equipped.item.Name} to inventory.");
                equippedItemsManager.EquippedItems[slotIndex] =
                    equipped.ChangeQuantity(remaining);
                RefreshQuickSlotUI();
                return 0;
            }
        }

        var maxQuickStack = newItem.item.IsStackable
            ? newItem.item.MaxStackSize
            : 1;
        var amountMovedToSlot = Mathf.Min(newItem.quantity, maxQuickStack);
        if (amountMovedToSlot <= 0)
            return 0;

        equippedItemsManager.EquippedItems[slotIndex] = new InventoryItem()
        {
            item = newItem.item,
            quantity = amountMovedToSlot,
            itemState = newItem.itemState
        };

        RefreshQuickSlotUI();
        return amountMovedToSlot;
    }

    private bool CanReturnEquippedItem(InventoryItem item)
    {
        if (CanAddItem(item.item, item.quantity))
            return true;

        FloatingTextManager.Instance.ShowWarningText(
            "Inventory is full",
            transform);
        return false;
    }

    private bool TryReturnQuickSlotToInventory(int slotIndex)
    {
        var item = equippedItemsManager.EquippedItems[slotIndex];
        if (item.IsEmpty)
            return false;

        equippedItemsManager.EquippedItems[slotIndex] = InventoryItem.GetEmptyItem();
        if (!CanAddItem(item.item, item.quantity))
        {
            equippedItemsManager.EquippedItems[slotIndex] = item;
            FloatingTextManager.Instance.ShowWarningText(
                "Inventory is full",
                transform);
            return false;
        }

        var remaining = AddItem(item);
        if (remaining > 0)
        {
            equippedItemsManager.EquippedItems[slotIndex] =
                item.ChangeQuantity(remaining);
            RefreshQuickSlotUI();
            Debug.LogError($"Could not return all {item.item.Name} to inventory.");
            return false;
        }

        RefreshQuickSlotUI();
        return true;
    }
    
    public void HandleDescriptionRequest(int itemIndex, bool isPlayerItem = true, string inventoryItemUiName = "")
    {
        var isInPlayerEquipment = true;
        InventoryItem inventoryItem;
        
        if (itemIndex == -1)
        {
            switch (inventoryItemUiName)
            {
                case "WeaponUI":
                    inventoryItem = equippedItemsManager.EquippedItems[0];
                    break;
                case "ArmorUI":
                    inventoryItem = equippedItemsManager.EquippedItems[1];
                    break;
                case "OutfitUI":
                    inventoryItem = equippedItemsManager.EquippedItems[2];
                    break;
                case "HelmetUI":
                    inventoryItem = equippedItemsManager.EquippedItems[3];
                    break;
                case "ShoesUI":
                    inventoryItem = equippedItemsManager.EquippedItems[4];
                    break;
                case "QuickSlot1":
                    inventoryItem = equippedItemsManager.EquippedItems[5];
                    break;
                case "QuickSlot2":
                    inventoryItem = equippedItemsManager.EquippedItems[6];
                    break;
                default:
                    throw new ArgumentException("Nie znaleziono przedmiotu do przeciągnięcia");
            }
        }
        else if(isPlayerItem)
        {
            inventoryItem = inventoryData.GetItemAt(itemIndex);
        }
        else
        {
            inventoryItem = ShopManager.Instance.SellerInventory.GetItemAt(itemIndex);
            isInPlayerEquipment = false;
        }
        
        if (inventoryItem.IsEmpty)
        {
            inventoryUI.ResetSelection();
            return;
        }
        var item = inventoryItem.item;
        var description = PrepareDescription(inventoryItem, isInPlayerEquipment);
        var language = LocalizationManager.Instance != null
            ? LocalizationManager.Instance.CurrentLanguage
            : GameLanguage.Polish;
        inventoryUI.UpdateDescription(itemIndex, isPlayerItem, item.Image,
            item.GetLocalizedName(language), description, inventoryItemUiName);
    }

    private string PrepareDescription(InventoryItem inventoryItem, bool isInPlayerEquipment)
    {
        var sb = new StringBuilder();
        GetDescriptionByType(sb, inventoryItem);
        sb.Append(isInPlayerEquipment
            ? $"Sell price: {inventoryItem.item.SellPrice}"
            : $"Buy price: {inventoryItem.item.BuyPrice}");
        foreach (var currentParam in inventoryItem.itemState)
        {
            var param = currentParam;
            var defaultParam = inventoryItem.item.DefaultParametersList
                .FirstOrDefault(p => p.itemParameter == param.itemParameter);

            sb.AppendLine();

            if (defaultParam.itemParameter != null)
            {
                sb.Append(
                    $"{currentParam.itemParameter.ParameterName}: " +
                    $"{currentParam.value} / {defaultParam.value}");
            }
            else
            {
                sb.Append(
                    $"{currentParam.itemParameter.ParameterName}: +{currentParam.value}");
            }
        }
        
        sb.AppendLine();
        sb.AppendLine();
        var language = LocalizationManager.Instance != null
            ? LocalizationManager.Instance.CurrentLanguage
            : GameLanguage.Polish;
        sb.Append(inventoryItem.item.GetLocalizedDescription(language));

        if (Player.Instance.IsNearBlacksmith &&
            inventoryItem.item.ItemType == ItemType.Weapon)
        {
            sb.AppendLine();
            sb.AppendLine();

            if (WorkManager.Instance.CanUpgrade())
            {
                var cost =
                    WorkManager.Instance.GetUpgradeCost(inventoryItem);

                var remaining =
                    WorkManager.Instance.GetRemainingUpgrades();

                sb.Append(
                    $"<color=#4CFF7A>" +
                    $"-{cost} gold → +2 damage" +
                    $"</color>"
                );

                sb.AppendLine();

                sb.Append(
                    $"<color=#AAAAAA>" +
                    $"{remaining} upgrades remaining" +
                    $"</color>"
                );
            }
            else
            {
                sb.Append(
                    "<color=#FFD700>" +
                    "NO UPGRADES REMAINING" +
                    "</color>"
                );
            }
        }
        
        var preparedDescription = sb.ToString();
        return LocalizationManager.Instance != null
            ? LocalizationManager.Instance.Translate(preparedDescription)
            : preparedDescription;
    }

    private void GetDescriptionByType(StringBuilder sb, InventoryItem inventoryItem)
    {
        switch (inventoryItem.item.ItemType)
        {
            case ItemType.Weapon:
                sb.Append(((WeaponItemSO)inventoryItem.item).GetStatsDescription());
                break;
            case ItemType.Edible:
                sb.Append(((EdibleItemSO)inventoryItem.item).GetStatsDescription());
                break;
            case ItemType.Armor:
                sb.Append(((ArmorItemSO)inventoryItem.item).GetStatsDescription());
                break;
            case ItemType.Letter:
                sb.Append(((LetterItemSO)inventoryItem.item).GetLetterContent());
                break;     
            case ItemType.Helmet:
                sb.Append(((HelmetItemSO)inventoryItem.item).GetStatsDescription());
                break;
            case ItemType.Shoes:
                sb.Append(((ShoesItemSO)inventoryItem.item).GetStatsDescription());
                break;
            default:
                sb.Append(inventoryItem.item.GetStatsDescription());
                break;
        }
    }

    public bool UseItemById(int itemId) => inventoryData.FindItemById(itemId);

    public bool HasUserQuestItem(string itemName, int quantity) =>  inventoryData.FindItemByName(itemName, quantity);

    public void TryRemoveQuestItems(string itemName, int quantity) => inventoryData.RemoveItemByName(itemName, quantity);
    public void Save()
    {
        var settings = SaveLoadManager.Instance.GetSettings();
        
        ES3.Save("playerInventory_items", inventoryData.inventoryItems, settings);
        ES3.Save("playerInventory_gold", inventoryData.Lunar, settings);
        ES3.Save("playerInventory_aullaCrystals", inventoryData.AullaCrystals, settings);
        ES3.Save("playerInventory_udrosCrystals", inventoryData.UdrosCrystals, settings);
        ES3.Save("playerInventory_equippedItems", equippedItemsManager.EquippedItems, settings);
    }

    public void Load()
    {
        var settings = SaveLoadManager.Instance != null
            ? SaveLoadManager.Instance.GetSettings()
            : null;
        if (settings == null)
            return;

        if (ES3.KeyExists("playerInventory_items", settings))
        {
            var items = ES3.Load<List<InventoryItem>>("playerInventory_items", settings);
            inventoryData.inventoryItems = items;
        }

        if (ES3.KeyExists("playerInventory_gold", settings))
        {
            var gold = ES3.Load<int>("playerInventory_gold", settings);
            inventoryData.Lunar = gold;
        }

        inventoryData.AullaCrystals = ES3.KeyExists("playerInventory_aullaCrystals", settings)
            ? Mathf.Max(0, ES3.Load<int>("playerInventory_aullaCrystals", settings))
            : 0;
        inventoryData.UdrosCrystals = ES3.KeyExists("playerInventory_udrosCrystals", settings)
            ? Mathf.Max(0, ES3.Load<int>("playerInventory_udrosCrystals", settings))
            : 0;

        MigrateCrystalsOutOfInventory();

        // inventoryData.NotifyInventoryUpdated();

        if (ES3.KeyExists("playerInventory_equippedItems", settings))
        {
           var equipped = ES3.Load<List<InventoryItem>>("playerInventory_equippedItems", settings);
           equippedItemsManager.EquippedItems = equipped;
           while (equippedItemsManager.EquippedItems.Count < 7)
               equippedItemsManager.EquippedItems.Add(InventoryItem.GetEmptyItem());

           // equippedItemsManager.InitializeEquippedSlots();
           WeaponManager.Instance.SetWeapon((WeaponItemSO)equippedItemsManager.EquippedItems[0].item, equippedItemsManager.EquippedItems[0].itemState, true);
           ArmorManager.Instance.SetArmor((ArmorItemSO)equippedItemsManager.EquippedItems[1].item, equippedItemsManager.EquippedItems[1].itemState, true);
           // OutfitManager.Instance.SetOutfit((OutfitItemSO)equippedItemsManager.EquippedItems[2].item, equippedItemsManager.EquippedItems[2].itemState, true);
           ArmorManager.Instance.SetHelmet((HelmetItemSO)equippedItemsManager.EquippedItems[3].item, equippedItemsManager.EquippedItems[3].itemState, true);
           ArmorManager.Instance.SetShoes((ShoesItemSO)equippedItemsManager.EquippedItems[4].item, equippedItemsManager.EquippedItems[4].itemState, true);
           QuickItemManager.Instance.SetQuickItem((EdibleItemSO)equippedItemsManager.EquippedItems[5].item, equippedItemsManager.EquippedItems[5].itemState, equippedItemsManager.EquippedItems[5].quantity,5, true);
           QuickItemManager.Instance.SetQuickItem((EdibleItemSO)equippedItemsManager.EquippedItems[6].item, equippedItemsManager.EquippedItems[6].itemState,equippedItemsManager.EquippedItems[6].quantity, 6,true);
        }
        
        inventoryData.NotifyInventoryUpdated();
        Debug.Log("Equipped loaded");
        equippedItemsManager.InitializeEquippedSlots();
        Debug.Log("Equipped UI refreshed");
    }
    
    private void OnDestroy()
    {
        if (inventoryData != null)
            inventoryData.OnInventoryUpdated -= UpdateInventoryUI;

        if (inventoryUI != null)
        {
            inventoryUI.OnDescriptionRequested -= HandleDescriptionRequest;
            inventoryUI.OnSwapItems -= HandleSwapItems;
            inventoryUI.OnStartDragging -= HandleDragging;
            inventoryUI.OnItemActionRequested -= HandleItemActionRequest;
        }

        if (ShopManager.Instance != null && ShopManager.Instance.SellerInventory != null)
            ShopManager.Instance.SellerInventory.OnInventoryUpdated -= UpdateSellerInventoryUI;
    }

    public void SwapQuickSlots(string targetSlotName, string draggedSlotName)
    {
        var targetIndex = GetQuickSlotIndex(targetSlotName);
        var draggedIndex = GetQuickSlotIndex(draggedSlotName);

        if (targetIndex == -1 || draggedIndex == -1) return;

        var equipped = equippedItemsManager.EquippedItems;

        var temp = equipped[targetIndex];
        equipped[targetIndex] = equipped[draggedIndex];
        equipped[draggedIndex] = temp;

        equippedItemsManager.InitializeEquippedSlots();
        QuickItemManager.Instance.RefreshUI();
        SkillsManager.Instance.RefreshSlotUI();
    }

    private int GetQuickSlotIndex(string slotName)
    {
        return slotName switch
        {
            "QuickSlot1" => 5,
            "QuickSlot2" => 6,
            _ => -1
        };
    }
    
    public int GetItemCount(InventoryItem item)
    {
        var count = 0;

        foreach (var inventoryItem in inventoryData.inventoryItems)
        {
            if (inventoryItem.IsEmpty)
                continue;

            if (inventoryItem.item.Name == item.item.Name)
            {
                count += inventoryItem.quantity;
            }
        }

        return count;
    }
    
    public bool IsEmptySlotInEquipment() => inventoryData.inventoryItems.Any(item => item.IsEmpty);
    
    public void ResetSelectedItem()
    {
        inventoryUI.ResetSelection();
    }

    public int GetGoldAmount() => inventoryData.Lunar;

    public int GetCrystalAmount(ItemSO currencyItem)
    {
        return GetCrystalCurrency(currencyItem) switch
        {
            CrystalCurrency.Aulla => inventoryData.AullaCrystals,
            CrystalCurrency.Udros => inventoryData.UdrosCrystals,
            _ => 0
        };
    }

    public bool HasCrystalCurrency(ItemSO currencyItem, int amount)
    {
        return amount >= 0 && GetCrystalAmount(currencyItem) >= amount &&
               GetCrystalCurrency(currencyItem) != CrystalCurrency.None;
    }

    public bool TrySpendCrystalCurrency(ItemSO currencyItem, int amount)
    {
        var currency = GetCrystalCurrency(currencyItem);
        if (currency == CrystalCurrency.None || amount <= 0 ||
            GetCrystalAmount(currencyItem) < amount)
            return false;

        ChangeCrystalAmount(currency, -amount);
        return true;
    }

    public void ResetCrystalBalances()
    {
        if (inventoryData == null)
            return;

        inventoryData.AullaCrystals = 0;
        inventoryData.UdrosCrystals = 0;

        if (inventoryData.inventoryItems != null)
        {
            for (var i = 0; i < inventoryData.inventoryItems.Count; i++)
            {
                var item = inventoryData.inventoryItems[i];
                if (!item.IsEmpty && GetCrystalCurrency(item.item) != CrystalCurrency.None)
                    inventoryData.inventoryItems[i] = InventoryItem.GetEmptyItem();
            }

            inventoryData.NotifyInventoryUpdated();
        }

        UpdateCrystalAmountsUI();
        OnInventoryChanged?.Invoke();
    }

    public static void ResetCrystalBalancesForNewGame()
    {
        if (Instance != null)
        {
            Instance.ResetCrystalBalances();
            _resetCrystalBalancesOnStart = false;
            return;
        }

        // The inventory manager may only be created after the new game scene loads.
        _resetCrystalBalancesOnStart = true;
    }

    private enum CrystalCurrency
    {
        None,
        Aulla,
        Udros
    }

    private CrystalCurrency GetCrystalCurrency(ItemSO item)
    {
        if (item == null)
            return CrystalCurrency.None;

        if (item == aullaCrystalItem || item == aullaKnowledgeItem ||
            item.Name == "Aulla crystal" || item.Name == "Aulla's Knowledge")
            return CrystalCurrency.Aulla;

        if (item == udrosCrystalItem || item.Name == "Udros crystal")
            return CrystalCurrency.Udros;

        return CrystalCurrency.None;
    }

    private void ChangeCrystalAmount(CrystalCurrency currency, int amount)
    {
        switch (currency)
        {
            case CrystalCurrency.Aulla:
                inventoryData.AullaCrystals = Mathf.Max(0, inventoryData.AullaCrystals + amount);
                break;
            case CrystalCurrency.Udros:
                inventoryData.UdrosCrystals = Mathf.Max(0, inventoryData.UdrosCrystals + amount);
                break;
            default:
                return;
        }

        UpdateCrystalAmountsUI();
        OnInventoryChanged?.Invoke();
    }

    private void UpdateCrystalAmountsUI()
    {
        var uiManager = FindFirstObjectByType<UIManager>();
        if (uiManager != null)
            uiManager.UpdateCrystalAmounts(inventoryData.AullaCrystals, inventoryData.UdrosCrystals);
    }

    private void MigrateCrystalsOutOfInventory()
    {
        if (inventoryData.inventoryItems == null)
            return;

        for (var i = 0; i < inventoryData.inventoryItems.Count; i++)
        {
            var stack = inventoryData.inventoryItems[i];
            if (stack.IsEmpty)
                continue;

            var currency = GetCrystalCurrency(stack.item);
            if (currency == CrystalCurrency.None)
                continue;

            ChangeCrystalAmount(currency, stack.quantity);
            inventoryData.inventoryItems[i] = InventoryItem.GetEmptyItem();
        }
    }
}
