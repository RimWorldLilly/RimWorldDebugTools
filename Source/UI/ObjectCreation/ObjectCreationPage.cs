using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// Hierarchical category panel, search field, scrollable grid and fixed settings row.
    /// </summary>
    public sealed class ObjectCreationPage
    {
        private readonly ObjectGrid objectGrid = new ObjectGrid();
        private readonly HashSet<string> expandedCategoryKeys = new HashSet<string>();

        private ObjectCategoryNode selectedCategoryNode;
        private ThingDef selectedDef;
        private ThingDef selectedStuff;
        private QualityCategory selectedQuality = QualityCategory.Normal;
        private int stackCount = 1;
        private string stackCountBuffer = "1";
        private string searchText = string.Empty;
        private string previousSearchText;
        private string previousFilterCategoryKey;
        private Vector2 categoryScrollPosition;
        private List<ObjectEntry> filteredEntries = new List<ObjectEntry>();

        public void Draw(Rect inRect, Action<ThingDef, ThingDef, int, QualityCategory?> onPlace)
        {
            const float settingsHeight = 48f;
            const float categoryFraction = 0.2f;
            const float panelGap = 8f;

            EnsureInitialCategory();

            Rect settingsRect = new Rect(
                inRect.x,
                inRect.yMax - settingsHeight,
                inRect.width,
                settingsHeight);

            Rect contentRect = new Rect(
                inRect.x,
                inRect.y,
                inRect.width,
                inRect.height - settingsHeight - panelGap);

            float categoryWidth = contentRect.width * categoryFraction;
            Rect categoryRect = new Rect(
                contentRect.x,
                contentRect.y,
                categoryWidth,
                contentRect.height);

            Rect objectRect = new Rect(
                categoryRect.xMax + panelGap,
                contentRect.y,
                contentRect.width - categoryWidth - panelGap,
                contentRect.height);

            DrawCategoryPanel(categoryRect);
            DrawObjectPanel(objectRect);
            ObjectSettingsBar.Draw(
                settingsRect,
                selectedDef,
                selectedStuff,
                SetSelectedStuff,
                selectedQuality,
                SetSelectedQuality,
                onPlace,
                ref stackCount,
                ref stackCountBuffer);
        }

        private void EnsureInitialCategory()
        {
            IReadOnlyList<ObjectCategoryNode> roots = ObjectCategoryProvider.RootNodes;
            if (selectedCategoryNode != null || roots.Count == 0)
            {
                return;
            }

            selectedCategoryNode = roots[0];
            foreach (ObjectCategoryNode root in roots)
            {
                expandedCategoryKeys.Add(root.Key);
            }

            InvalidateFilter();
        }

        private void DrawCategoryPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            Text.Font = GameFont.Small;
            Widgets.Label(
                new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 26f),
                "카테고리");

            Rect treeRect = new Rect(
                rect.x + 4f,
                rect.y + 34f,
                rect.width - 8f,
                rect.height - 40f);

            ObjectCategoryNode updatedSelection = ObjectCategoryTree.Draw(
                treeRect,
                ObjectCategoryProvider.RootNodes,
                selectedCategoryNode,
                expandedCategoryKeys,
                ref categoryScrollPosition);

            if (updatedSelection != selectedCategoryNode)
            {
                selectedCategoryNode = updatedSelection;
                selectedDef = null;
                selectedStuff = null;
                selectedQuality = QualityCategory.Normal;
                stackCount = 1;
                stackCountBuffer = "1";
                objectGrid.ResetScroll();
                InvalidateFilter();
            }
        }

        private void DrawObjectPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            Rect searchLabelRect = new Rect(rect.x + 8f, rect.y + 7f, 48f, 28f);
            Rect searchRect = new Rect(
                searchLabelRect.xMax + 4f,
                rect.y + 6f,
                rect.width - 20f - searchLabelRect.width,
                28f);

            Text.Font = GameFont.Small;
            Widgets.Label(searchLabelRect, "검색");
            string updatedSearch = Widgets.TextField(searchRect, searchText);
            if (updatedSearch != searchText)
            {
                searchText = updatedSearch;
                InvalidateFilter();
            }

            EnsureFilteredEntries();

            Rect gridRect = new Rect(
                rect.x + 8f,
                searchRect.yMax + 6f,
                rect.width - 16f,
                rect.height - (searchRect.yMax - rect.y) - 14f);

            objectGrid.Draw(
                gridRect,
                filteredEntries,
                selectedDef,
                OnObjectSelected);
        }

        private void SetSelectedStuff(ThingDef stuff)
        {
            selectedStuff = stuff;
        }

        private void SetSelectedQuality(QualityCategory quality)
        {
            selectedQuality = quality;
        }

        private void OnObjectSelected(ThingDef def)
        {
            if (selectedDef == def)
            {
                return;
            }

            selectedDef = def;
            selectedStuff = null;
            selectedQuality = QualityCategory.Normal;
            stackCount = 1;
            stackCountBuffer = "1";
        }

        private void InvalidateFilter()
        {
            previousSearchText = null;
            previousFilterCategoryKey = null;
        }

        private void EnsureFilteredEntries()
        {
            EnsureInitialCategory();
            string categoryKey = selectedCategoryNode != null
                ? selectedCategoryNode.Key
                : string.Empty;

            if (previousSearchText == searchText &&
                previousFilterCategoryKey == categoryKey)
            {
                return;
            }

            string query = searchText.Trim();
            IEnumerable<ObjectEntry> entries = selectedCategoryNode != null
                ? selectedCategoryNode.Entries
                : Enumerable.Empty<ObjectEntry>();

            if (!query.NullOrEmpty())
            {
                entries = entries.Where(entry =>
                    entry.Label.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0
                    || entry.DefName.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
            }

            filteredEntries = entries.ToList();
            previousSearchText = searchText;
            previousFilterCategoryKey = categoryKey;
            objectGrid.ResetScroll();

            if (selectedDef != null && !filteredEntries.Any(entry => entry.Definition == selectedDef))
            {
                selectedDef = null;
                selectedStuff = null;
                selectedQuality = QualityCategory.Normal;
                stackCount = 1;
                stackCountBuffer = "1";
            }
        }
    }
}
