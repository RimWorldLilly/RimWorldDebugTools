using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;
using Lilly.RimWorldDebugTools;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// Hierarchical category panel, search field, scrollable grid and fixed settings row.
    /// </summary>
    public sealed class ObjectCreationPage
    {
        private const string FavoritesCategoryKey = "favorites";
        private readonly ObjectGrid objectGrid = new ObjectGrid();
        private readonly HashSet<string> expandedCategoryKeys = new HashSet<string>();
        private readonly DebugToolsSettings settings;
        private List<ObjectCategoryNode> categoryRoots;

        private ObjectCategoryNode selectedCategoryNode;
        private ThingDef selectedDef;
        private ThingDef selectedStuff;
        private QualityCategory selectedQuality = QualityCategory.Normal;
        // Session-wide settings: keep the requested stack count while the game process is running.
        private static int sessionStackCount = 1;
        private static string sessionStackCountBuffer = "1";
        private string searchText = string.Empty;
        private string categorySearchText = string.Empty;
        private string previousSearchText;
        private string previousFilterCategoryKey;
        private Vector2 categoryScrollPosition;
        private bool previewSizeSliderDragging;
        private const int DefaultPreviewSize = 60;
        private const int MinimumPreviewSize = 48;
        private const int MaximumPreviewSize = 160;
        private const int PreviewSizeStep = 8;
        private List<ObjectEntry> filteredEntries = new List<ObjectEntry>();

        public ObjectCreationPage(DebugToolsSettings settings)
        {
            this.settings = settings;
        }

        public void Draw(Rect inRect, Action<ThingDef, ThingDef, int, QualityCategory?> onPlace)
        {
            const float settingsHeight = 48f;
            const float categoryFraction = 0.13333334f;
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
                ref sessionStackCount,
                ref sessionStackCountBuffer);
        }

        private List<ObjectCategoryNode> GetCategoryRoots()
        {
            if (categoryRoots == null) RefreshCategoryRoots();
            return categoryRoots;
        }

        private void RefreshCategoryRoots()
        {
            IReadOnlyList<ObjectCategoryNode> mainRoots = ObjectCategoryProvider.RootNodes;
            List<ObjectEntry> favoriteEntries = mainRoots.SelectMany(root => root.Entries)
                .Where(entry => IsFavorite(entry.Definition))
                .Distinct()
                .OrderBy(entry => entry.Label, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(entry => entry.DefName, StringComparer.OrdinalIgnoreCase)
                .ToList();
            categoryRoots = new List<ObjectCategoryNode>(mainRoots.Count + 1)
            {
                new ObjectCategoryNode(FavoritesCategoryKey, "★ 즐겨찾기", favoriteEntries)
            };
            categoryRoots.AddRange(mainRoots);
        }

        private void EnsureInitialCategory()
        {
            List<ObjectCategoryNode> roots = GetCategoryRoots();
            if (selectedCategoryNode != null || roots.Count == 0)
            {
                return;
            }

            selectedCategoryNode = roots.Count > 1 ? roots[1] : roots[0];
            foreach (ObjectCategoryNode root in roots)
            {
                expandedCategoryKeys.Add(root.Key);
            }

            InvalidateFilter();
        }

        private void DrawCategoryPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            List<ObjectCategoryNode> roots = GetCategoryRoots();

            Text.Font = GameFont.Small;
            Widgets.Label(
                new Rect(rect.x + 8f, rect.y + 4f, rect.width - 16f, 22f),
                "카테고리");

            Widgets.Label(
                new Rect(rect.x + 6f, rect.y + 27f, rect.width - 12f, 18f),
                "카테고리 검색");

            Rect categorySearchRect = new Rect(
                rect.x + 6f,
                rect.y + 45f,
                rect.width - 12f,
                24f);

            Color previousGuiColor = GUI.color;
            Widgets.DrawBoxSolid(categorySearchRect, new Color(0.10f, 0.10f, 0.10f, 1f));
            GUI.color = Color.white;
            string updatedCategorySearch = Widgets.TextField(categorySearchRect, categorySearchText);

            if (updatedCategorySearch.NullOrEmpty())
            {
                GameFont placeholderFont = Text.Font;
                TextAnchor placeholderAnchor = Text.Anchor;
                GUI.color = new Color(0.68f, 0.68f, 0.68f, 1f);
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                Widgets.Label(
                    new Rect(categorySearchRect.x + 5f, categorySearchRect.y, categorySearchRect.width - 10f, categorySearchRect.height),
                    "카테고리 이름 입력");
                Text.Font = placeholderFont;
                Text.Anchor = placeholderAnchor;
            }

            GUI.color = previousGuiColor;
            Widgets.DrawBox(categorySearchRect, 1, null);

            if (updatedCategorySearch != categorySearchText)
            {
                categorySearchText = updatedCategorySearch;
                categoryScrollPosition = Vector2.zero;
            }

            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;

            const float actionGap = 4f;
            const float actionHeight = 22f;
            float actionX = rect.x + 6f;
            float actionY = rect.y + 75f;
            float actionWidth = (rect.width - 12f - actionGap) * 0.5f;

            bool expandAll = Widgets.ButtonText(
                new Rect(actionX, actionY, actionWidth, actionHeight),
                "모두 펼치기",
                true,
                true,
                true,
                TextAnchor.MiddleCenter);

            bool collapseAll = Widgets.ButtonText(
                new Rect(actionX + actionWidth + actionGap, actionY, actionWidth, actionHeight),
                "모두 접기",
                true,
                true,
                true,
                TextAnchor.MiddleCenter);

            Text.Font = previousFont;
            Text.Anchor = previousAnchor;

            if (expandAll)
            {
                ObjectCategoryTree.ExpandAll(roots, expandedCategoryKeys);
            }

            if (collapseAll)
            {
                CollapseAllCategories();
            }

            Rect treeRect = new Rect(
                rect.x + 4f,
                rect.y + 101f,
                rect.width - 8f,
                rect.height - 107f);

            ObjectCategoryNode updatedSelection = ObjectCategoryTree.Draw(
                treeRect,
                roots,
                selectedCategoryNode,
                expandedCategoryKeys,
                categorySearchText,
                ref categoryScrollPosition);

            if (updatedSelection != selectedCategoryNode)
            {
                selectedCategoryNode = updatedSelection;
                selectedDef = null;
                selectedStuff = null;
                selectedQuality = QualityCategory.Normal;
                objectGrid.ResetScroll();
                InvalidateFilter();
            }
        }

        private void CollapseAllCategories()
        {
            List<ObjectCategoryNode> roots = GetCategoryRoots();
            ObjectCategoryNode selectedRoot = roots.FirstOrDefault(
                root => ContainsNode(root, selectedCategoryNode));

            ObjectCategoryTree.CollapseAll(expandedCategoryKeys);

            // Keep the current selection visible after collapsing the tree.
            if (selectedRoot != null && selectedCategoryNode != selectedRoot)
            {
                selectedCategoryNode = selectedRoot;
                objectGrid.ResetScroll();
                InvalidateFilter();
            }
        }

        private static bool ContainsNode(ObjectCategoryNode parent, ObjectCategoryNode target)
        {
            if (parent == null || target == null)
            {
                return false;
            }

            if (parent == target)
            {
                return true;
            }

            foreach (ObjectCategoryNode child in parent.Children)
            {
                if (ContainsNode(child, target))
                {
                    return true;
                }
            }

            return false;
        }

        private void DrawObjectPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            Rect searchLabelRect = new Rect(rect.x + 8f, rect.y + 7f, 66f, 28f);
            const float sizeControlWidth = 198f;
            const float rightMargin = 8f;
            Rect sizeControlRect = new Rect(
                rect.xMax - rightMargin - sizeControlWidth,
                rect.y + 6f,
                sizeControlWidth,
                28f);
            Rect searchRect = new Rect(
                searchLabelRect.xMax + 4f,
                rect.y + 6f,
                sizeControlRect.x - searchLabelRect.xMax - 10f,
                28f);

            Text.Font = GameFont.Small;
            Widgets.Label(searchLabelRect, "항목 검색");
            string updatedSearch = Widgets.TextField(searchRect, searchText);
            if (updatedSearch != searchText)
            {
                searchText = updatedSearch;
                InvalidateFilter();
            }

            DrawPreviewSizeControl(sizeControlRect);
            EnsureFilteredEntries();

            Rect gridRect = new Rect(
                rect.x + 8f,
                searchRect.yMax + 6f,
                rect.width - 16f,
                rect.height - (searchRect.yMax - rect.y) - 14f);

            objectGrid.Draw(
                gridRect,
                filteredEntries,
                settings?.ObjectPreviewSize ?? DefaultPreviewSize,
                selectedDef,
                OnObjectSelected,
                IsFavorite,
                ToggleFavorite);
        }

        private void DrawPreviewSizeControl(Rect rect)
        {
            if (settings == null)
                return;

            int size = settings.ObjectPreviewSize;
            const float buttonWidth = 24f;
            const float valueWidth = 42f;
            const float gap = 4f;
            float sliderWidth = rect.width - buttonWidth * 2f - valueWidth - gap * 3f;

            Rect minusRect = new Rect(rect.x, rect.y, buttonWidth, rect.height);
            Rect sliderRect = new Rect(minusRect.xMax + gap, rect.y, sliderWidth, rect.height);
            Rect plusRect = new Rect(sliderRect.xMax + gap, rect.y, buttonWidth, rect.height);
            Rect valueRect = new Rect(plusRect.xMax + gap, rect.y, valueWidth, rect.height);

            if (Widgets.ButtonText(minusRect, "−") && size > MinimumPreviewSize)
            {
                settings.ObjectPreviewSize = size - PreviewSizeStep;
                objectGrid.ResetScroll();
                ModEntry.Instance?.WriteSettings();
            }

            if (string.Equals(Event.current.rawType.ToString(), "mouseDown", StringComparison.OrdinalIgnoreCase)
                && sliderRect.Contains(Event.current.mousePosition))
            {
                previewSizeSliderDragging = true;
            }

            int sliderValue = Mathf.RoundToInt(Widgets.HorizontalSlider(
                sliderRect, size, MinimumPreviewSize, MaximumPreviewSize, false, null, null, null, 1f));
            if (sliderValue != size)
            {
                settings.ObjectPreviewSize = sliderValue;
                objectGrid.ResetScroll();
            }

            if (Widgets.ButtonText(plusRect, "+") && size < MaximumPreviewSize)
            {
                settings.ObjectPreviewSize = size + PreviewSizeStep;
                objectGrid.ResetScroll();
                ModEntry.Instance?.WriteSettings();
            }

            if (previewSizeSliderDragging &&
                string.Equals(Event.current.rawType.ToString(), "mouseUp", StringComparison.OrdinalIgnoreCase))
            {
                previewSizeSliderDragging = false;
                ModEntry.Instance?.WriteSettings();
            }

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(valueRect, settings.ObjectPreviewSize + "px");
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;

            TooltipHandler.TipRegion(rect, "객체 미리보기 크기 (48~160px, 8px 단위 버튼)");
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
        }

        private bool IsFavorite(ThingDef def) => settings != null && settings.IsFavorite(def);

        private void ToggleFavorite(ThingDef def)
        {
            if (settings == null || def == null) return;
            bool favoritesSelected = selectedCategoryNode != null && selectedCategoryNode.Key == FavoritesCategoryKey;
            settings.ToggleFavorite(def);
            ModEntry.Instance?.WriteSettings();
            RefreshCategoryRoots();
            if (favoritesSelected) selectedCategoryNode = categoryRoots[0];
            InvalidateFilter();
            objectGrid.ResetScroll();
        }

        private void InvalidateFilter()
        {
            previousSearchText = null;
            previousFilterCategoryKey = null;
        }

        private void EnsureFilteredEntries()
        {
            EnsureInitialCategory();
            string query = searchText.Trim();
            bool searchingAcrossCategories = !query.NullOrEmpty();

            // A typed object query is global: it must not be intersected with the
            // currently selected category. Without a query, category browsing
            // remains scoped to the selected node and its descendants.
            string categoryKey = !searchingAcrossCategories && selectedCategoryNode != null
                ? selectedCategoryNode.Key
                : string.Empty;

            if (previousSearchText == searchText &&
                previousFilterCategoryKey == categoryKey)
            {
                return;
            }

            IEnumerable<ObjectEntry> entries;
            if (searchingAcrossCategories)
            {
                entries = ObjectCategoryProvider.RootNodes
                    .SelectMany(root => root.Entries)
                    .Distinct();
            }
            else
            {
                entries = selectedCategoryNode != null
                    ? selectedCategoryNode.Entries
                    : Enumerable.Empty<ObjectEntry>();
            }

            if (searchingAcrossCategories)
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
            }
        }
    }
}
