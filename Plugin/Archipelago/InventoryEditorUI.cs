using System.Collections.Generic;
using UnityEngine;

namespace TSB_Archipelago.Archipelago;

public class InventoryEditorUI : MonoBehaviour
{
    private Rect windowRect = new Rect(50, 50, 600, 700);

    private Vector2 itemScroll;
    private Vector2 knowledgeScroll;
    private Vector2 upgradeScroll;

    private int currentTab = 0;

    private bool visible = false;

    private string search = "";

    private const int WindowId = 8675309;

    private void Update()
    {
        // Change this key if you want.
        if (Input.GetKeyDown(KeyCode.F8))
        {
            visible = !visible;
        }
    }

    private void OnGUI()
    {
        if (!visible)
            return;

        windowRect = GUI.Window(WindowId, windowRect, DrawWindow, "Sexy Brutale State Editor");
    }

    private void DrawWindow(int id)
    {
        GUILayout.BeginVertical();

        GUILayout.Label("F8 - Close");

        GUILayout.Space(5);

        GUILayout.BeginHorizontal();

        if (GUILayout.Toggle(currentTab == 0, "Items", "Button"))
            currentTab = 0;

        if (GUILayout.Toggle(currentTab == 1, "Knowledge", "Button"))
            currentTab = 1;

        if (GUILayout.Toggle(currentTab == 2, "Upgrades", "Button"))
            currentTab = 2;

        GUILayout.EndHorizontal();

        GUILayout.Space(5);

        GUILayout.BeginHorizontal();

        GUILayout.Label("Search:", GUILayout.Width(55));

        search = GUILayout.TextField(search);

        GUILayout.EndHorizontal();

        GUILayout.Space(5);

        switch (currentTab)
        {
            case 0:
                DrawItems();
                break;

            case 1:
                DrawKnowledge();
                break;

            case 2:
                DrawUpgrades();
                break;
        }

        GUILayout.EndVertical();

        GUI.DragWindow(new Rect(0, 0, windowRect.width, 25));
    }

    private bool MatchesSearch(string uid)
    {
        if (string.IsNullOrEmpty(search))
            return true;

        if (string.IsNullOrEmpty(uid))
            return false;

        return uid.ToLower().Contains(search.ToLower());
    }

    // -------------------------------------------------
    // ITEMS
    // -------------------------------------------------

    private void DrawItems()
    {
        GUILayout.BeginHorizontal();

        if (GUILayout.Button("Give All"))
        {
            List<InventoryItem> copy = new List<InventoryItem>(Inventory.Items);

            foreach (InventoryItem item in copy)
            {
                InventoryEditor.GiveItem(item);
            }
        }

        if (GUILayout.Button("Remove All"))
        {
            List<InventoryItem> copy = new List<InventoryItem>(Inventory.Items);

            foreach (InventoryItem item in copy)
            {
                InventoryEditor.RemoveItem(item);
            }
        }

        GUILayout.EndHorizontal();

        itemScroll = GUILayout.BeginScrollView(itemScroll);

        List<InventoryItem> items = new List<InventoryItem>(Inventory.Items);

        items.Sort(
            delegate(InventoryItem a, InventoryItem b)
            {
                return string.Compare(
                    a.InternalUID,
                    b.InternalUID,
                    System.StringComparison.Ordinal
                );
            }
        );

        foreach (InventoryItem item in items)
        {
            if (item == null)
                continue;

            string uid = item.InternalUID;

            if (!MatchesSearch(uid))
                continue;

            bool owned = InventoryEditor.HasItem(item);

            GUILayout.BeginHorizontal();

            bool wanted = GUILayout.Toggle(owned, "", GUILayout.Width(25));

            GUILayout.Label(uid);

            if (wanted != owned)
            {
                if (wanted)
                {
                    InventoryEditor.GiveItem(item);
                }
                else
                {
                    InventoryEditor.RemoveItem(item);
                }
            }

            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
    }

    // -------------------------------------------------
    // KNOWLEDGE
    // -------------------------------------------------

    private void DrawKnowledge()
    {
        GUILayout.Label("Knowledge removal is currently runtime-only.");

        knowledgeScroll = GUILayout.BeginScrollView(knowledgeScroll);

        List<KnowledgeItem> knowledge = new List<KnowledgeItem>(Inventory.Knowledge);

        knowledge.Sort(
            delegate(KnowledgeItem a, KnowledgeItem b)
            {
                return string.Compare(
                    a.InternalUID,
                    b.InternalUID,
                    System.StringComparison.Ordinal
                );
            }
        );

        foreach (KnowledgeItem entry in knowledge)
        {
            if (entry == null)
                continue;

            string uid = entry.InternalUID;

            if (!MatchesSearch(uid))
                continue;

            bool owned = InventoryEditor.HasKnowledge(entry);

            GUILayout.BeginHorizontal();

            bool wanted = GUILayout.Toggle(owned, "", GUILayout.Width(25));

            GUILayout.Label(uid);

            if (wanted != owned)
            {
                if (wanted)
                {
                    InventoryEditor.GiveKnowledge(entry);
                }
                else
                {
                    InventoryEditor.RemoveKnowledgeRuntime(entry);
                }
            }

            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
    }

    // -------------------------------------------------
    // UPGRADES
    // -------------------------------------------------

    private void DrawUpgrades()
    {
        upgradeScroll = GUILayout.BeginScrollView(upgradeScroll);

        List<UpgradeItem> upgrades = new List<UpgradeItem>(Inventory.Upgrades);

        upgrades.Sort(
            delegate(UpgradeItem a, UpgradeItem b)
            {
                return string.Compare(
                    a.InternalUID,
                    b.InternalUID,
                    System.StringComparison.Ordinal
                );
            }
        );

        foreach (UpgradeItem upgrade in upgrades)
        {
            if (upgrade == null)
                continue;

            string uid = upgrade.InternalUID;

            if (!MatchesSearch(uid))
                continue;

            bool active = InventoryEditor.HasUpgrade(upgrade);

            GUILayout.BeginHorizontal();

            bool wanted = GUILayout.Toggle(active, "", GUILayout.Width(25));

            GUILayout.Label(uid);

            if (wanted != active)
            {
                InventoryEditor.SetUpgrade(upgrade, wanted);
            }

            GUILayout.EndHorizontal();
        }

        GUILayout.EndScrollView();
    }
}
