using System;
using System.Collections.Generic;
using System.Linq;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.TextureExtraction
{
    /// <summary>
    /// Searchable, scrollable texture grid with per-entry selection and fixed actions.
    /// </summary>
    public sealed class TextureExtractionPage
    {
        private const float TileSpacing = 6f;
        private const int DefaultPreviewSize = 96;
        private const int MinimumPreviewSize = 48;
        private const int MaximumPreviewSize = 160;
        private const int PreviewSizeStep = 8;

        private readonly HashSet<string> selectedKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private List<TextureEntry> allEntries = new List<TextureEntry>();
        private List<TextureEntry> filteredEntries = new List<TextureEntry>();
        private string searchText = string.Empty;
        private Vector2 gridScrollPosition;
        private bool catalogLoaded;
        private bool previewSizeSliderDragging;

        public void Draw(Rect inRect)
        {
            const float footerHeight = 50f;
            const float panelGap = 8f;

            Widgets.DrawMenuSection(inRect);

            Rect footerRect = new Rect(
                inRect.x + 1f,
                inRect.yMax - footerHeight,
                inRect.width - 2f,
                footerHeight);

            Rect contentRect = new Rect(
                inRect.x + 8f,
                inRect.y + 6f,
                inRect.width - 16f,
                inRect.height - footerHeight - panelGap - 12f);

            if (!catalogLoaded)
            {
                RefreshCatalog();
            }

            DrawSearchBar(new Rect(contentRect.x, contentRect.y, contentRect.width, 30f));

            Rect gridRect = new Rect(
                contentRect.x,
                contentRect.y + 36f,
                contentRect.width,
                contentRect.height - 36f);

            DrawTextureGrid(gridRect);
            DrawFooter(footerRect);
        }

        private void DrawSearchBar(Rect rect)
        {
            const float refreshWidth = 92f;
            const float countWidth = 130f;
            const float sizeControlWidth = 198f;
            const float labelWidth = 78f;
            const float gap = 6f;

            Rect labelRect = new Rect(rect.x, rect.y, labelWidth, rect.height);
            Rect refreshRect = new Rect(rect.xMax - refreshWidth, rect.y, refreshWidth, rect.height);
            Rect countRect = new Rect(
                refreshRect.x - countWidth - gap,
                rect.y,
                countWidth,
                rect.height);
            Rect sizeControlRect = new Rect(
                countRect.x - sizeControlWidth - gap,
                rect.y,
                sizeControlWidth,
                rect.height);
            Rect searchRect = new Rect(
                labelRect.xMax + gap,
                rect.y,
                sizeControlRect.x - labelRect.xMax - gap * 2f,
                rect.height);

            Text.Font = GameFont.Small;
            Widgets.Label(labelRect, "텍스처 검색");

            string updatedSearch = Widgets.TextField(searchRect, searchText);
            if (updatedSearch != searchText)
            {
                searchText = updatedSearch;
                RebuildFilter();
            }

            if (string.IsNullOrEmpty(searchText))
            {
                GameFont oldFont = Text.Font;
                TextAnchor oldAnchor = Text.Anchor;
                Color oldColor = GUI.color;

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleLeft;
                GUI.color = new Color(0.64f, 0.64f, 0.64f, 1f);
                Widgets.Label(
                    new Rect(searchRect.x + 5f, searchRect.y, searchRect.width - 10f, searchRect.height),
                    "이름, 경로, 모드 이름 검색");

                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                GUI.color = oldColor;
            }

            DrawPreviewSizeControl(sizeControlRect);

            Widgets.Label(
                countRect,
                string.Format("검색 결과 {0} / {1}", filteredEntries.Count, allEntries.Count));

            if (Widgets.ButtonText(refreshRect, "새로고침"))
            {
                RefreshCatalog();
            }
        }

        private void DrawPreviewSizeControl(Rect rect)
        {
            DebugToolsSettings settings = ModEntry.Instance?.Settings;
            if (settings == null)
                return;

            int size = settings.TexturePreviewSize;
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
                settings.TexturePreviewSize = size - PreviewSizeStep;
                gridScrollPosition = Vector2.zero;
                ModEntry.Instance.WriteSettings();
            }

            if (string.Equals(Event.current.rawType.ToString(), "mouseDown", StringComparison.OrdinalIgnoreCase) && sliderRect.Contains(Event.current.mousePosition))
                previewSizeSliderDragging = true;

            int sliderValue = Mathf.RoundToInt(Widgets.HorizontalSlider(
                sliderRect, size, MinimumPreviewSize, MaximumPreviewSize, false, null, null, null, 1f));
            if (sliderValue != size)
            {
                settings.TexturePreviewSize = sliderValue;
                gridScrollPosition = Vector2.zero;
            }

            if (Widgets.ButtonText(plusRect, "+") && size < MaximumPreviewSize)
            {
                settings.TexturePreviewSize = size + PreviewSizeStep;
                gridScrollPosition = Vector2.zero;
                ModEntry.Instance.WriteSettings();
            }

            if (previewSizeSliderDragging && string.Equals(Event.current.rawType.ToString(), "mouseUp", StringComparison.OrdinalIgnoreCase))
            {
                previewSizeSliderDragging = false;
                ModEntry.Instance.WriteSettings();
            }

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(valueRect, settings.TexturePreviewSize + "px");
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;

            TooltipHandler.TipRegion(rect, "텍스처 미리보기 크기 (48~160px, 8px 단위 버튼)");
        }

        private void DrawTextureGrid(Rect outRect)
        {
            const float scrollbarAllowance = 20f;
            int previewSize = ModEntry.Instance?.Settings?.TexturePreviewSize ?? DefaultPreviewSize;
            float tileWidth = previewSize + 14f;
            float tileHeight = previewSize + 56f;
            float gridWidth = Mathf.Max(tileWidth, outRect.width - scrollbarAllowance);
            int columns = Mathf.Max(
                1,
                Mathf.FloorToInt((gridWidth + TileSpacing) / (tileWidth + TileSpacing)));

            int rows = Mathf.CeilToInt(filteredEntries.Count / (float)columns);
            float strideX = tileWidth + TileSpacing;
            float strideY = tileHeight + TileSpacing;
            float contentHeight = Mathf.Max(outRect.height, rows * strideY);
            float contentWidth = columns * strideX - TileSpacing;
            Rect viewRect = new Rect(0f, 0f, contentWidth, contentHeight);

            Widgets.BeginScrollView(outRect, ref gridScrollPosition, viewRect, true);
            try
            {
                if (filteredEntries.Count == 0)
                {
                    Text.Font = GameFont.Small;
                    Widgets.Label(
                        new Rect(8f, 8f, Mathf.Max(80f, contentWidth - 16f), 30f),
                        allEntries.Count == 0
                            ? "로드된 텍스처가 없습니다. 새로고침으로 다시 검색할 수 있습니다."
                            : "검색 결과가 없습니다.");
                    return;
                }

                int firstRow = Mathf.Max(0, Mathf.FloorToInt(gridScrollPosition.y / strideY));
                int lastRow = Mathf.Min(
                    rows - 1,
                    Mathf.CeilToInt((gridScrollPosition.y + outRect.height) / strideY));

                int firstIndex = firstRow * columns;
                int lastIndex = Mathf.Min(filteredEntries.Count - 1, ((lastRow + 1) * columns) - 1);

                for (int index = firstIndex; index <= lastIndex; index++)
                {
                    TextureEntry entry = filteredEntries[index];
                    int column = index % columns;
                    int row = index / columns;

                    Rect tileRect = new Rect(
                        column * strideX,
                        row * strideY,
                        tileWidth,
                        tileHeight);

                    DrawTextureTile(tileRect, entry);
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private void DrawTextureTile(Rect tileRect, TextureEntry entry)
        {
            GameFont previousFont = Text.Font;
            TextAnchor previousAnchor = Text.Anchor;
            Color previousColor = GUI.color;

            bool isSelected = selectedKeys.Contains(entry.Key);

            Widgets.DrawBoxSolid(
                tileRect,
                isSelected
                    ? new Color(0.24f, 0.34f, 0.40f, 1f)
                    : new Color(0.17f, 0.17f, 0.17f, 1f));

            if (isSelected)
            {
                Widgets.DrawBox(tileRect, 2);
            }
            else
            {
                Widgets.DrawHighlightIfMouseover(tileRect);
            }

            Rect previewRect = new Rect(
                tileRect.x + 7f,
                tileRect.y + 22f,
                tileRect.width - 14f,
                tileRect.width - 14f);

            Texture2D texture = entry.Texture;
            if (texture != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(previewRect, texture, ScaleMode.ScaleToFit, true);
            }
            else
            {
                Widgets.DrawBoxSolid(previewRect, new Color(0.11f, 0.11f, 0.11f, 1f));
                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = new Color(0.65f, 0.65f, 0.65f, 1f);
                Widgets.Label(previewRect, "미리보기 없음");
            }

            Rect checkRect = new Rect(tileRect.xMax - 21f, tileRect.y + 2f, 18f, 18f);
            DrawSelectionBox(checkRect, isSelected);

            string displayName = entry.DisplayName;
            if (displayName.Length > 15)
            {
                displayName = displayName.Substring(0, 14) + "…";
            }

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.white;
            Widgets.Label(
                new Rect(tileRect.x + 2f, tileRect.y + tileRect.width + 10f, tileRect.width - 4f, 14f),
                displayName);

            string dimensions = texture == null
                ? "해상도 확인 불가"
                : string.Format("{0} × {1}", texture.width, texture.height);

            GUI.color = new Color(0.68f, 0.68f, 0.68f, 1f);
            Widgets.Label(
                new Rect(tileRect.x + 2f, tileRect.y + tileRect.width + 24f, tileRect.width - 4f, 13f),
                dimensions);

            Text.Anchor = previousAnchor;
            Text.Font = previousFont;
            GUI.color = previousColor;

            TooltipHandler.TipRegion(
                tileRect,
                entry.DisplayName + "\n" +
                entry.SourceName + " (" + entry.PackageId + ")\n" +
                entry.AssetPath + "\n" +
                dimensions + "\n" +
                (isSelected ? "선택됨" : "선택되지 않음"));

            if (Widgets.ButtonInvisible(checkRect, true) || Widgets.ButtonInvisible(tileRect, true))
            {
                ToggleSelection(entry);
            }
        }

        private static void DrawSelectionBox(Rect rect, bool selected)
        {
            Widgets.DrawBoxSolid(
                rect,
                selected
                    ? new Color(0.76f, 0.62f, 0.31f, 1f)
                    : new Color(0.08f, 0.08f, 0.08f, 0.9f));

            Widgets.DrawBox(rect, 1);

            if (selected)
            {
                GameFont oldFont = Text.Font;
                TextAnchor oldAnchor = Text.Anchor;
                Color oldColor = GUI.color;

                Text.Font = GameFont.Tiny;
                Text.Anchor = TextAnchor.MiddleCenter;
                GUI.color = Color.white;
                Widgets.Label(rect, "✓");

                Text.Font = oldFont;
                Text.Anchor = oldAnchor;
                GUI.color = oldColor;
            }
        }

        private void DrawFooter(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.13f, 0.13f, 0.13f, 1f));

            const float buttonWidth = 174f;
            const float extractWidth = 150f;
            const float gap = 8f;

            Rect selectRect = new Rect(
                rect.x + 8f,
                rect.y + 9f,
                buttonWidth,
                32f);

            Rect extractRect = new Rect(
                rect.xMax - extractWidth - 8f,
                rect.y + 9f,
                extractWidth,
                32f);

            bool allFilteredSelected = filteredEntries.Count > 0 &&
                filteredEntries.All(entry => selectedKeys.Contains(entry.Key));

            string selectLabel = allFilteredSelected
                ? "필터된 항목 선택 해제"
                : "필터된 항목 전체 체크";

            if (Widgets.ButtonText(selectRect, selectLabel))
            {
                ToggleFilteredSelection(allFilteredSelected);
            }

            Text.Font = GameFont.Small;
            Rect countRect = new Rect(
                selectRect.xMax + gap,
                rect.y + 9f,
                Mathf.Max(80f, extractRect.x - selectRect.xMax - gap * 2f),
                32f);

            Widgets.Label(countRect, string.Format("선택: {0}개", selectedKeys.Count));

            if (Widgets.ButtonText(extractRect, string.Format("PNG 추출 ({0})", selectedKeys.Count)))
            {
                OpenFolderPicker();
            }
        }

        private void ToggleSelection(TextureEntry entry)
        {
            if (!selectedKeys.Add(entry.Key))
            {
                selectedKeys.Remove(entry.Key);
            }
        }

        private void ToggleFilteredSelection(bool clearSelection)
        {
            foreach (TextureEntry entry in filteredEntries)
            {
                if (clearSelection)
                {
                    selectedKeys.Remove(entry.Key);
                }
                else
                {
                    selectedKeys.Add(entry.Key);
                }
            }
        }

        private void OpenFolderPicker()
        {
            List<TextureEntry> selectedEntries = allEntries
                .Where(entry => selectedKeys.Contains(entry.Key))
                .ToList();

            if (selectedEntries.Count == 0)
            {
                Messages.Message("추출할 텍스처를 먼저 선택하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Find.WindowStack.Add(new TextureFolderPickerWindow(delegate(string folderPath)
            {
                Find.WindowStack.Add(new TextureExportProgressWindow(selectedEntries, folderPath));
            }));
        }

        private void RefreshCatalog()
        {
            try
            {
                allEntries = TextureCatalog.Scan();
                HashSet<string> availableKeys = new HashSet<string>(
                    allEntries.Select(entry => entry.Key),
                    StringComparer.OrdinalIgnoreCase);
                selectedKeys.RemoveWhere(key => !availableKeys.Contains(key));

                catalogLoaded = true;
                RebuildFilter();
                gridScrollPosition = Vector2.zero;
            }
            catch (Exception ex)
            {
                Log.Error("[RimWorldDebugTools] Texture catalog refresh failed: " + ex);
                allEntries = new List<TextureEntry>();
                filteredEntries = new List<TextureEntry>();
                catalogLoaded = true;
            }
        }

        private void RebuildFilter()
        {
            string query = (searchText ?? string.Empty).Trim();
            if (string.IsNullOrEmpty(query))
            {
                filteredEntries = allEntries.ToList();
            }
            else
            {
                filteredEntries = allEntries.Where(entry =>
                    Contains(entry.DisplayName, query) ||
                    Contains(entry.AssetPath, query) ||
                    Contains(entry.RelativePath, query) ||
                    Contains(entry.SourceName, query) ||
                    Contains(entry.PackageId, query)).ToList();
            }

            gridScrollPosition = Vector2.zero;
        }

        private static bool Contains(string source, string query)
        {
            return !string.IsNullOrEmpty(source) &&
                source.IndexOf(query, StringComparison.CurrentCultureIgnoreCase) >= 0;
        }
    }
}
