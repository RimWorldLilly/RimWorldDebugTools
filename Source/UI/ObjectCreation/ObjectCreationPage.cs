using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// Category panel, search field, scrollable grid and fixed settings row.
    /// </summary>
    public sealed class ObjectCreationPage
    {
        private readonly ObjectGrid objectGrid = new ObjectGrid();

        private ObjectCategory selectedCategory = ObjectCategory.Buildings;
        private ThingDef selectedDef;
        private ThingDef selectedStuff;
        private int stackCount = 1;
        private string stackCountBuffer = "1";
        private string searchText = string.Empty;
        private string previousSearchText;
        private ObjectCategory previousFilterCategory = ObjectCategory.Buildings;
        private List<ObjectEntry> filteredEntries = new List<ObjectEntry>();

        public void Draw(Rect inRect, Action<ThingDef, ThingDef, int> onPlace)
        {
            const float settingsHeight = 48f;
            const float categoryFraction = 0.2f;
            const float panelGap = 8f;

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
                onPlace,
                ref stackCount,
                ref stackCountBuffer);
        }

        private void DrawCategoryPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            Text.Font = GameFont.Small;
            Widgets.Label(
                new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 28f),
                "카테고리");

            float y = rect.y + 38f;
            const float rowHeight = 34f;

            foreach (ObjectCategory category in ObjectCategoryProvider.Categories)
            {
                Rect rowRect = new Rect(rect.x + 4f, y, rect.width - 8f, rowHeight);
                bool selected = selectedCategory == category;

                if (selected)
                {
                    Widgets.DrawHighlightSelected(rowRect);
                }

                int count = ObjectCategoryProvider.GetEntries(category).Count;
                string label = ObjectCategoryProvider.LabelFor(category) + " (" + count + ")";

                if (Widgets.ButtonText(
                    rowRect,
                    label,
                    false,
                    true,
                    true,
                    TextAnchor.MiddleLeft))
                {
                    if (selectedCategory != category)
                    {
                        selectedCategory = category;
                        selectedDef = null;
                        selectedStuff = null;
                        stackCount = 1;
                        stackCountBuffer = "1";
                        objectGrid.ResetScroll();
                        InvalidateFilter();
                    }
                }

                y += rowHeight;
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

        private void OnObjectSelected(ThingDef def)
        {
            if (selectedDef == def)
            {
                return;
            }

            selectedDef = def;
            selectedStuff = null;
            stackCount = 1;
            stackCountBuffer = "1";
        }

        private void InvalidateFilter()
        {
            previousSearchText = null;
        }

        private void EnsureFilteredEntries()
        {
            if (previousSearchText == searchText && previousFilterCategory == selectedCategory)
            {
                return;
            }

            string query = searchText.Trim();
            IEnumerable<ObjectEntry> entries = ObjectCategoryProvider.GetEntries(selectedCategory);

            if (!query.NullOrEmpty())
            {
                entries = entries.Where(entry =>
                    entry.Label.IndexOf(query, System.StringComparison.CurrentCultureIgnoreCase) >= 0
                    || entry.DefName.IndexOf(query, System.StringComparison.OrdinalIgnoreCase) >= 0);
            }

            filteredEntries = entries.ToList();
            previousSearchText = searchText;
            previousFilterCategory = selectedCategory;
            objectGrid.ResetScroll();

            if (selectedDef != null && !filteredEntries.Any(entry => entry.Definition == selectedDef))
            {
                selectedDef = null;
                selectedStuff = null;
                stackCount = 1;
                stackCountBuffer = "1";
            }
        }
    }
}
