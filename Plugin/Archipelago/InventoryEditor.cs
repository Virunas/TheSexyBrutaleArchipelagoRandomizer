using System.Collections.Generic;

namespace TSB_Archipelago.Archipelago;

public static class InventoryEditor
{
    public static CharacterInventory Player
    {
        get { return PopulationHandler.GetPlayerInventory(); }
    }

    // ---------- ITEMS ----------

    public static IEnumerable<InventoryItem> GetItems()
    {
        return Inventory.Items;
    }

    public static bool HasItem(InventoryItem item)
    {
        if (item == null)
            return false;

        ItemContainer container = item.GetContainer();

        return container != null && container.IsPlayer();
    }

    public static bool GiveItem(InventoryItem item)
    {
        if (item == null)
            return false;

        return item.AttemptAcquisitionBy("player", InventoryItem.eNotificationLevel.eSilent);
    }

    public static bool RemoveItem(InventoryItem item)
    {
        if (item == null)
            return false;

        if (!HasItem(item))
            return false;

        return item.AttemptDropBy("player", InventoryItem.eNotificationLevel.eSilent);
    }

    public static void SetItem(InventoryItem item, bool owned)
    {
        if (owned)
            GiveItem(item);
        else
            RemoveItem(item);
    }

    // ---------- KNOWLEDGE ----------

    public static IEnumerable<KnowledgeItem> GetKnowledge()
    {
        return Inventory.Knowledge;
    }

    public static bool HasKnowledge(KnowledgeItem knowledge)
    {
        CharacterInventory player = Player;

        return player != null
            && knowledge != null
            && player.Knowledge != null
            && player.Knowledge.Contains(knowledge);
    }

    public static bool GiveKnowledge(KnowledgeItem knowledge)
    {
        CharacterInventory player = Player;

        if (player == null || knowledge == null)
            return false;

        return player.GainKnowledge(knowledge, InventoryItem.eNotificationLevel.eSilent);
    }

    // TEMPORARY:
    // This removes it from the current runtime state,
    // but we still need to remove its persistent "Knowledge"
    // entry properly.
    public static bool RemoveKnowledgeRuntime(KnowledgeItem knowledge)
    {
        CharacterInventory player = Player;

        if (player == null || player.Knowledge == null || knowledge == null)
            return false;

        return player.Knowledge.Remove(knowledge);
    }

    // ---------- UPGRADES ----------

    public static IEnumerable<UpgradeItem> GetUpgrades()
    {
        return Inventory.Upgrades;
    }

    public static bool HasUpgrade(UpgradeItem upgrade)
    {
        return upgrade != null && upgrade.IsActive;
    }

    public static void SetUpgrade(UpgradeItem upgrade, bool active)
    {
        if (upgrade == null)
            return;

        Inventory.SetUpgradeActive(upgrade.InternalUID, active);
    }
}
