using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using LudeonTK;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.PawnGeneration
{
    /// <summary>
    /// Mod-grouped browser for living world pawns and optional Fixed Pawn Generate definitions.
    /// Only visible tiles request portraits; the game's portrait cache is reused.
    /// </summary>
    public sealed class PawnGenerationPage
    {
        private const float FooterHeight = 68f;
        private const float TileGap = 6f;
        private const int DefaultPreviewSize = 96;
        private const int MinimumPreviewSize = 48;
        private const int MaximumPreviewSize = 160;
        private const int PreviewSizeStep = 8;
        private const int MaxCachedFixedPreviews = 1;
        private const float PawnTileImageProcessInterval = 0.08f;
        private const int MaxCachedTileLoadsPerDraw = 8;

        private readonly List<PawnEntry> allEntries = new List<PawnEntry>();
        private readonly List<PawnEntry> filteredEntries = new List<PawnEntry>();
        private readonly List<ModGroup> modGroups = new List<ModGroup>();
        private readonly Dictionary<string, PreviewEntry> fixedPreviewCache =
            new Dictionary<string, PreviewEntry>(StringComparer.OrdinalIgnoreCase);
        private readonly Queue<string> fixedPreviewOrder = new Queue<string>();
        private readonly PawnTileImageCache tileImageCache = PawnTileImageCacheSession.Cache;
        private readonly Queue<PawnEntry> pendingTileImageEntries = new Queue<PawnEntry>();
        private readonly HashSet<string> pendingTileImageKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> failedTileImageKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> validatedTileImageKeys =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        private Vector2 modScrollPosition;
        private Vector2 pawnScrollPosition;
        private string modSearch = string.Empty;
        private string pawnSearch = string.Empty;
        private string selectedModKey;
        private string selectedEntryKey;
        private PawnEntry selectedEntry;
        private Pawn selectedWorldPawn;
        private PawnKindDef selectedPawnKind;
        private Def selectedFixedPawnDef;
        private List<PawnKindDef> selectedPawnKinds = new List<PawnKindDef>();
        private ListFilter listFilter = ListFilter.All;
        private bool catalogLoaded;
        private bool filtersDirty = true;
        private bool pageVisible;
        private float nextTileImageProcessTime;
        private bool previewSizeSliderDragging;

        public void OnPageOpened()
        {
            if (pageVisible)
                return;

            pageVisible = true;
            validatedTileImageKeys.Clear();
            PawnTileImageCacheSession.Open();
            EnsureCatalog();
            EnsureFilteredEntries();

            if (pendingTileImageEntries.Count == 0)
                QueueAllPawnTileImages();
        }

        public void OnPageHidden()
        {
            if (!pageVisible)
                return;

            pageVisible = false;
            pendingTileImageEntries.Clear();
            pendingTileImageKeys.Clear();
            validatedTileImageKeys.Clear();
        }

        public void OnWindowClosed()
        {
            pageVisible = false;
            pendingTileImageEntries.Clear();
            pendingTileImageKeys.Clear();
            validatedTileImageKeys.Clear();
            PawnTileImageCacheSession.Close();
        }

        public void Draw(Rect inRect)
        {
            Widgets.DrawMenuSection(inRect);
            EnsureCatalog();
            EnsureFilteredEntries();
            ProcessNextPawnTileImage();

            Rect footerRect = new Rect(
                inRect.x + 1f,
                inRect.yMax - FooterHeight,
                inRect.width - 2f,
                FooterHeight);

            Rect contentRect = new Rect(
                inRect.x + 8f,
                inRect.y + 6f,
                inRect.width - 16f,
                inRect.height - FooterHeight - 18f);

            const float panelGap = 8f;
            float modWidth = contentRect.width * 0.23f;
            Rect modRect = new Rect(contentRect.x, contentRect.y, modWidth, contentRect.height);
            Rect browserRect = new Rect(
                modRect.xMax + panelGap,
                contentRect.y,
                contentRect.width - modWidth - panelGap,
                contentRect.height);

            DrawModPanel(modRect);
            DrawPawnBrowser(browserRect);
            DrawSelectionFooter(footerRect);
        }

        private void EnsureCatalog()
        {
            if (!catalogLoaded)
            {
                RefreshCatalog();
            }
        }

        private void RefreshCatalog()
        {
            ClearFixedPreviewCache();
            pendingTileImageEntries.Clear();
            pendingTileImageKeys.Clear();
            failedTileImageKeys.Clear();
            allEntries.Clear();

            if (Find.WorldPawns != null)
            {
                foreach (Pawn pawn in Find.WorldPawns.AllPawnsAlive)
                {
                    if (pawn != null && !pawn.Dead && !pawn.Destroyed)
                    {
                        allEntries.Add(PawnEntry.ForWorldPawn(pawn));
                    }
                }
            }

            if (FixedPawnOptionalApi.IsAvailable)
            {
                foreach (Def def in FixedPawnOptionalApi.GetDefinitions())
                {
                    if (def != null)
                    {
                        allEntries.Add(PawnEntry.ForFixedPawn(def));
                    }
                }
            }

            allEntries.Sort((left, right) =>
            {
                int modCompare = StringComparer.CurrentCultureIgnoreCase.Compare(
                    left.ModDisplayName,
                    right.ModDisplayName);
                if (modCompare != 0)
                {
                    return modCompare;
                }

                int labelCompare = StringComparer.CurrentCultureIgnoreCase.Compare(
                    left.DisplayName,
                    right.DisplayName);
                return labelCompare != 0
                    ? labelCompare
                    : StringComparer.OrdinalIgnoreCase.Compare(left.DefName, right.DefName);
            });

            catalogLoaded = true;
            filtersDirty = true;

            selectedEntry = allEntries.FirstOrDefault(entry => entry.Key == selectedEntryKey);
            if (selectedEntry == null)
            {
                ClearSelection();
            }

            if (pageVisible)
                QueueAllPawnTileImages();
        }

        private void EnsureFilteredEntries()
        {
            if (!filtersDirty)
            {
                return;
            }

            IEnumerable<PawnEntry> source = allEntries.Where(entry =>
                listFilter == ListFilter.All ||
                (listFilter == ListFilter.WorldPawns && !entry.IsFixedPawn) ||
                (listFilter == ListFilter.FixedPawns && entry.IsFixedPawn));

            modGroups.Clear();
            foreach (IGrouping<string, PawnEntry> group in source
                .GroupBy(entry => entry.ModKey)
                .OrderBy(group => group.First().ModDisplayName, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
            {
                PawnEntry first = group.First();
                modGroups.Add(new ModGroup(
                    group.Key,
                    first.ModDisplayName,
                    first.ModPackageId,
                    group.Count()));
            }

            string search = (pawnSearch ?? string.Empty).Trim();
            filteredEntries.Clear();

            foreach (PawnEntry entry in source)
            {
                if (selectedModKey != null && entry.ModKey != selectedModKey)
                {
                    continue;
                }

                if (!string.IsNullOrEmpty(search) &&
                    !ContainsIgnoreCase(entry.DisplayName, search) &&
                    !ContainsIgnoreCase(entry.DefName, search) &&
                    !ContainsIgnoreCase(entry.ModDisplayName, search) &&
                    !ContainsIgnoreCase(entry.ModPackageId, search))
                {
                    continue;
                }

                filteredEntries.Add(entry);
            }

            filtersDirty = false;
        }

        private void DrawModPanel(Rect rect)
        {
            Widgets.DrawMenuSection(rect);
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(rect.x + 8f, rect.y + 5f, rect.width - 16f, 22f), "소속 모드");

            Rect searchRect = new Rect(rect.x + 6f, rect.y + 30f, rect.width - 12f, 26f);
            string nextSearch = Widgets.TextField(searchRect, modSearch);
            if (nextSearch != modSearch)
            {
                modSearch = nextSearch;
                modScrollPosition = Vector2.zero;
            }

            Rect listRect = new Rect(
                rect.x + 4f,
                rect.y + 62f,
                rect.width - 8f,
                rect.height - 68f);

            float rowHeight = 29f;
            float viewHeight = (modGroups.Count + 1) * rowHeight + 4f;
            Rect viewRect = new Rect(
                0f,
                0f,
                Mathf.Max(1f, listRect.width - 16f),
                Mathf.Max(listRect.height, viewHeight));

            Widgets.BeginScrollView(listRect, ref modScrollPosition, viewRect, true);
            try
            {
                float y = 2f;
                DrawModRow(
                    new Rect(0f, y, viewRect.width, rowHeight - 2f),
                    null,
                    "전체 모드",
                    CountForCurrentFilter(),
                    selectedModKey == null);
                y += rowHeight;

                string filterText = (modSearch ?? string.Empty).Trim();
                foreach (ModGroup group in modGroups)
                {
                    if (!string.IsNullOrEmpty(filterText) &&
                        !ContainsIgnoreCase(group.Name, filterText) &&
                        !ContainsIgnoreCase(group.PackageId, filterText))
                    {
                        continue;
                    }

                    DrawModRow(
                        new Rect(0f, y, viewRect.width, rowHeight - 2f),
                        group.Key,
                        group.Name,
                        group.Count,
                        selectedModKey == group.Key);
                    y += rowHeight;
                }

                if (modGroups.Count == 0)
                {
                    GUI.color = Color.gray;
                    Widgets.Label(new Rect(6f, y + 4f, viewRect.width - 12f, 32f), "표시할 모드가 없습니다.");
                    GUI.color = Color.white;
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }
        }

        private int CountForCurrentFilter()
        {
            // The grouped counts were already calculated when filters changed.
            // Never scan every world pawn again during each GUI repaint.
            return modGroups.Sum(group => group.Count);
        }

        private void DrawModRow(Rect rect, string key, string name, int count, bool selected)
        {
            Widgets.DrawBoxSolid(
                rect,
                selected
                    ? new Color(0.20f, 0.34f, 0.45f, 0.96f)
                    : new Color(0.12f, 0.12f, 0.12f, 0.55f));

            if (!selected)
            {
                Widgets.DrawHighlightIfMouseover(rect);
            }

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleLeft;
            GUI.color = selected ? Color.white : new Color(0.84f, 0.84f, 0.84f, 1f);
            Widgets.Label(new Rect(rect.x + 7f, rect.y, rect.width - 50f, rect.height), name);

            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = selected ? Color.white : Color.gray;
            Widgets.Label(new Rect(rect.xMax - 42f, rect.y, 36f, rect.height), count.ToString("N0"));

            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            GUI.color = oldColor;

            if (Widgets.ButtonInvisible(rect, true) && selectedModKey != key)
            {
                selectedModKey = key;
                pawnScrollPosition = Vector2.zero;
                filtersDirty = true;
                EnsureFilteredEntries();
            }
        }

        private void DrawPawnBrowser(Rect rect)
        {
            Widgets.DrawMenuSection(rect);

            Rect searchRow = new Rect(rect.x + 8f, rect.y + 6f, rect.width - 16f, 28f);
            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(searchRow.x, searchRow.y, 84f, searchRow.height), "폰 검색");

            const float sizeControlWidth = 198f;
            const float refreshWidth = 88f;
            Rect searchField = new Rect(
                searchRow.x + 86f,
                searchRow.y,
                searchRow.width - 86f - sizeControlWidth - refreshWidth - 8f,
                searchRow.height);

            string nextSearch = Widgets.TextField(searchField, pawnSearch);
            if (nextSearch != pawnSearch)
            {
                pawnSearch = nextSearch;
                pawnScrollPosition = Vector2.zero;
                filtersDirty = true;
                EnsureFilteredEntries();
            }

            Rect sizeControlRect = new Rect(searchField.xMax + 4f, searchRow.y, sizeControlWidth, searchRow.height);
            DrawPreviewSizeControl(sizeControlRect);

            Rect refreshRect = new Rect(searchRow.xMax - refreshWidth, searchRow.y, refreshWidth, searchRow.height);
            if (Widgets.ButtonText(refreshRect, "목록 갱신"))
            {
                RefreshCatalog();
                EnsureFilteredEntries();
            }

            Rect filterRow = new Rect(rect.x + 8f, rect.y + 39f, rect.width - 16f, 27f);
            float filterGap = 4f;
            float filterWidth = (filterRow.width - filterGap * 2f) / 3f;

            DrawFilterButton(
                new Rect(filterRow.x, filterRow.y, filterWidth, filterRow.height),
                "전체",
                ListFilter.All);
            DrawFilterButton(
                new Rect(filterRow.x + filterWidth + filterGap, filterRow.y, filterWidth, filterRow.height),
                "월드 폰",
                ListFilter.WorldPawns);
            DrawFilterButton(
                new Rect(filterRow.x + (filterWidth + filterGap) * 2f, filterRow.y, filterWidth, filterRow.height),
                "고정 폰",
                ListFilter.FixedPawns);

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleRight;
            GUI.color = Color.gray;
            Text.Anchor = TextAnchor.MiddleLeft;
            Widgets.Label(
                new Rect(rect.x + 8f, rect.y + 66f, 250f, 20f),
                "실물 PNG 썸네일 · 변경 시 자동 갱신");
            Text.Anchor = TextAnchor.MiddleRight;
            Widgets.Label(
                new Rect(rect.x + 260f, rect.y + 66f, rect.width - 268f, 20f),
                filteredEntries.Count.ToString("N0") + "개");
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            GUI.color = oldColor;

            Rect gridRect = new Rect(
                rect.x + 6f,
                rect.y + 90f,
                rect.width - 12f,
                rect.height - 96f);

            DrawPawnGrid(gridRect);
        }

        private void DrawPreviewSizeControl(Rect rect)
        {
            DebugToolsSettings settings = ModEntry.Instance?.Settings;
            if (settings == null)
                return;

            int size = settings.PawnPreviewSize;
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
                settings.PawnPreviewSize = size - PreviewSizeStep;
                pawnScrollPosition = Vector2.zero;
                ModEntry.Instance.WriteSettings();
            }

            if (string.Equals(Event.current.rawType.ToString(), "mouseDown", StringComparison.OrdinalIgnoreCase) && sliderRect.Contains(Event.current.mousePosition))
                previewSizeSliderDragging = true;

            int sliderValue = Mathf.RoundToInt(Widgets.HorizontalSlider(
                sliderRect, size, MinimumPreviewSize, MaximumPreviewSize, false, null, null, null, 1f));
            if (sliderValue != size)
            {
                settings.PawnPreviewSize = sliderValue;
                pawnScrollPosition = Vector2.zero;
            }

            if (Widgets.ButtonText(plusRect, "+") && size < MaximumPreviewSize)
            {
                settings.PawnPreviewSize = size + PreviewSizeStep;
                pawnScrollPosition = Vector2.zero;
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
            Widgets.Label(valueRect, settings.PawnPreviewSize + "px");
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;

            TooltipHandler.TipRegion(rect, "폰 미리보기 크기 (48~160px, 8px 단위 버튼)");
        }

        private void DrawFilterButton(Rect rect, string label, ListFilter filter)
        {
            bool selected = listFilter == filter;
            Widgets.DrawBoxSolid(
                rect,
                selected
                    ? new Color(0.22f, 0.36f, 0.48f, 1f)
                    : new Color(0.13f, 0.13f, 0.13f, 1f));

            if (selected)
            {
                Widgets.DrawBox(rect, 1);
            }
            else
            {
                Widgets.DrawHighlightIfMouseover(rect);
            }

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            Widgets.Label(rect, label);
            Text.Font = oldFont;
            Text.Anchor = oldAnchor;

            if (Widgets.ButtonInvisible(rect, true) && listFilter != filter)
            {
                listFilter = filter;
                selectedModKey = null;
                pawnScrollPosition = Vector2.zero;
                filtersDirty = true;
                EnsureFilteredEntries();
            }
        }

        private void DrawPawnGrid(Rect outRect)
        {
            if (outRect.width <= 0f || outRect.height <= 0f)
            {
                return;
            }


            int previewSize = ModEntry.Instance?.Settings?.PawnPreviewSize ?? DefaultPreviewSize;
            float tileWidth = previewSize + 16f;
            float tileHeight = previewSize + 48f;
            int columns = Mathf.Max(
                1,
                Mathf.FloorToInt((outRect.width + TileGap) / (tileWidth + TileGap)));
            int rows = Mathf.CeilToInt(filteredEntries.Count / (float)columns);
            float strideX = tileWidth + TileGap;
            float strideY = tileHeight + TileGap;
            float contentHeight = Mathf.Max(outRect.height, rows * strideY);
            float contentWidth = Mathf.Max(outRect.width - 16f, columns * strideX - TileGap);
            Rect viewRect = new Rect(0f, 0f, contentWidth, contentHeight);

            Widgets.BeginScrollView(outRect, ref pawnScrollPosition, viewRect, true);
            try
            {
                if (filteredEntries.Count == 0)
                {
                    GUI.color = Color.gray;
                    string message = listFilter == ListFilter.FixedPawns && !FixedPawnOptionalApi.IsAvailable
                        ? "Fixed Pawn Generate가 설치되어 있지 않습니다."
                        : "표시할 폰이 없습니다.";
                    Widgets.Label(new Rect(10f, 10f, contentWidth - 20f, 36f), message);
                    GUI.color = Color.white;
                    return;
                }

                int firstRow = Mathf.Max(0, Mathf.FloorToInt(pawnScrollPosition.y / strideY));
                int lastRow = Mathf.Min(
                    rows - 1,
                    Mathf.CeilToInt((pawnScrollPosition.y + outRect.height) / strideY));

                int firstIndex = firstRow * columns;
                int lastIndex = Mathf.Min(filteredEntries.Count - 1, ((lastRow + 1) * columns) - 1);

                for (int index = firstIndex; index <= lastIndex; index++)
                {
                    int column = index % columns;
                    int row = index / columns;
                    Rect tileRect = new Rect(column * strideX, row * strideY, tileWidth, tileHeight);
                    DrawPawnTile(tileRect, filteredEntries[index]);
                }
            }
            finally
            {
                Widgets.EndScrollView();
            }

        }

        private void DrawPawnTile(Rect tileRect, PawnEntry entry)
        {
            bool selected = entry.Key == selectedEntryKey;
            Widgets.DrawBoxSolid(
                tileRect,
                selected
                    ? new Color(0.22f, 0.35f, 0.44f, 1f)
                    : new Color(0.15f, 0.15f, 0.15f, 0.96f));

            if (selected)
            {
                Widgets.DrawBox(tileRect, 2);
            }
            else
            {
                Widgets.DrawHighlightIfMouseover(tileRect);
            }

            Rect portraitRect = new Rect(
                tileRect.x + 8f,
                tileRect.y + 5f,
                tileRect.width - 16f,
                tileRect.width - 16f);
            Widgets.DrawBoxSolid(portraitRect, new Color(0.08f, 0.08f, 0.08f, 1f));

            Texture2D tileImage = validatedTileImageKeys.Contains(entry.Key)
                ? tileImageCache.GetMemoryTexture(entry.Key)
                : null;
            if (tileImage != null)
            {
                GUI.color = Color.white;
                GUI.DrawTexture(portraitRect.ContractedBy(2f), tileImage, ScaleMode.ScaleToFit, true);
            }
            else
            {
                DrawFallbackIcon(entry, portraitRect.ContractedBy(8f));
            }

            GameFont oldFont = Text.Font;
            TextAnchor oldAnchor = Text.Anchor;
            Color oldColor = GUI.color;

            Text.Font = GameFont.Tiny;
            Text.Anchor = TextAnchor.MiddleCenter;
            GUI.color = Color.white;

            string label = entry.DisplayName;
            if (label.Length > 18)
            {
                label = label.Substring(0, 17) + "…";
            }

            Widgets.Label(
                new Rect(tileRect.x + 3f, portraitRect.yMax + 2f, tileRect.width - 6f, 17f),
                label);

            GUI.color = new Color(0.68f, 0.76f, 0.82f, 1f);
            string typeLabel = entry.IsFixedPawn
                ? (FixedPawnOptionalApi.IsUnique(entry.FixedPawnDef) ? "고정 폰 ★" : "고정 폰")
                : "월드 폰";
            Widgets.Label(
                new Rect(tileRect.x + 3f, portraitRect.yMax + 18f, tileRect.width - 6f, 14f),
                typeLabel);

            Text.Font = oldFont;
            Text.Anchor = oldAnchor;
            GUI.color = oldColor;

            TooltipHandler.TipRegion(
                tileRect,
                entry.DisplayName + "\n" + entry.DefName + "\n" + entry.ModDisplayName);

            if (Widgets.ButtonInvisible(tileRect, true))
            {
                SelectEntry(entry);
            }
        }

        private void QueueAllPawnTileImages()
        {
            pendingTileImageEntries.Clear();
            pendingTileImageKeys.Clear();
            failedTileImageKeys.Clear();
            validatedTileImageKeys.Clear();

            foreach (PawnEntry entry in allEntries)
            {
                if (entry != null && pendingTileImageKeys.Add(entry.Key))
                    pendingTileImageEntries.Enqueue(entry);
            }
        }

        private void ProcessNextPawnTileImage()
        {
            if (!pageVisible ||
                Event.current.type != EventType.Repaint ||
                pendingTileImageEntries.Count == 0)
            {
                return;
            }

            int cacheLoadsThisDraw = 0;
            while (pendingTileImageEntries.Count > 0 &&
                cacheLoadsThisDraw < MaxCachedTileLoadsPerDraw)
            {
                PawnEntry entry = pendingTileImageEntries.Dequeue();
                pendingTileImageKeys.Remove(entry.Key);

                if (failedTileImageKeys.Contains(entry.Key))
                    continue;

                string signature;
                try
                {
                    signature = entry.IsFixedPawn
                        ? PawnTileImageCache.BuildFixedPawnSignature(
                            entry.FixedPawnDef,
                            FixedPawnOptionalApi.GetPawnKind(entry.FixedPawnDef),
                            FixedPawnOptionalApi.GetRace(entry.FixedPawnDef))
                        : PawnTileImageCache.BuildPawnAppearanceSignature(entry.WorldPawn);

                    Texture2D cachedTexture;
                    if (tileImageCache.TryLoad(entry.Key, signature, out cachedTexture))
                    {
                        validatedTileImageKeys.Add(entry.Key);
                        cacheLoadsThisDraw++;
                        continue;
                    }
                }
                catch (Exception exception)
                {
                    failedTileImageKeys.Add(entry.Key);
                    Log.Warning(
                        "[RimWorld Debug Tools] Could not validate pawn tile PNG for " +
                        entry.DefName + ": " + exception.Message);
                    cacheLoadsThisDraw++;
                    continue;
                }

                if (Time.realtimeSinceStartup < nextTileImageProcessTime)
                {
                    if (pendingTileImageKeys.Add(entry.Key))
                        pendingTileImageEntries.Enqueue(entry);
                    return;
                }

                try
                {
                    Pawn pawn = entry.IsFixedPawn
                        ? GetFixedPreviewPawn(entry)
                        : entry.WorldPawn;

                    if (pawn == null || pawn.Destroyed)
                        throw new InvalidOperationException("폰 미리보기를 생성할 수 없습니다.");

                    List<string> graphicPaths = PawnTileImageCache.CollectPawnGraphicPaths(pawn);
                    RenderTexture portrait = PortraitsCache.Get(
                        pawn,
                        new Vector2(PawnTileImageCache.ThumbnailSize, PawnTileImageCache.ThumbnailSize),
                        Rot4.South,
                        Vector3.zero,
                        1f,
                        true,
                        false,
                        true,
                        true);

                    if (portrait == null)
                        throw new InvalidOperationException("게임에서 폰 초상화를 반환하지 않았습니다.");

                    tileImageCache.Save(entry.Key, signature, graphicPaths, portrait);
                    validatedTileImageKeys.Add(entry.Key);
                }
                catch (Exception exception)
                {
                    failedTileImageKeys.Add(entry.Key);
                    Log.Warning(
                        "[RimWorld Debug Tools] Could not create pawn tile PNG for " +
                        entry.DefName + ": " + exception.Message);
                }
                finally
                {
                    nextTileImageProcessTime =
                        Time.realtimeSinceStartup + PawnTileImageProcessInterval;
                }

                // Only one cache miss (actual render) per interval. PNG cache hits
                // above are batched so scrolling does not evict and reload thumbnails.
                return;
            }
        }

        private static void DrawFallbackIcon(PawnEntry entry, Rect rect)
        {
            if (entry.IsFixedPawn)
            {
                PawnKindDef kind = FixedPawnOptionalApi.GetPawnKind(entry.FixedPawnDef);
                if (kind != null)
                {
                    Widgets.DefIcon(rect, kind);
                    return;
                }

                ThingDef race = FixedPawnOptionalApi.GetRace(entry.FixedPawnDef);
                if (race != null)
                {
                    Widgets.DefIcon(rect, race);
                    return;
                }
            }
            else if (entry.WorldPawn != null && entry.WorldPawn.kindDef != null)
            {
                Widgets.DefIcon(rect, entry.WorldPawn.kindDef);
                return;
            }

            GUI.color = Color.gray;
            Widgets.Label(rect, "폰");
            GUI.color = Color.white;
        }

        private Pawn GetFixedPreviewPawn(PawnEntry entry)
        {
            string key = entry.Key;
            PreviewEntry cached;

            if (fixedPreviewCache.TryGetValue(key, out cached))
            {
                return cached.Pawn != null && !cached.Pawn.Destroyed ? cached.Pawn : null;
            }

            bool owned;
            Pawn pawn = FixedPawnOptionalApi.GeneratePreviewPawn(entry.FixedPawnDef, out owned);
            if (pawn == null)
            {
                fixedPreviewCache[key] = new PreviewEntry(null, false);
                fixedPreviewOrder.Enqueue(key);
                return null;
            }

            while (fixedPreviewCache.Count >= MaxCachedFixedPreviews && fixedPreviewOrder.Count > 0)
            {
                string oldestKey = fixedPreviewOrder.Dequeue();
                PreviewEntry oldest;
                if (fixedPreviewCache.TryGetValue(oldestKey, out oldest))
                {
                    fixedPreviewCache.Remove(oldestKey);
                    DestroyOwnedPreview(oldest);
                }
            }

            fixedPreviewCache[key] = new PreviewEntry(pawn, owned);
            fixedPreviewOrder.Enqueue(key);
            return pawn;
        }

        private void ClearFixedPreviewCache()
        {
            foreach (PreviewEntry preview in fixedPreviewCache.Values)
            {
                DestroyOwnedPreview(preview);
            }

            fixedPreviewCache.Clear();
            fixedPreviewOrder.Clear();
        }

        private static void DestroyOwnedPreview(PreviewEntry preview)
        {
            if (preview == null || !preview.Owned || preview.Pawn == null ||
                preview.Pawn.Destroyed || preview.Pawn.Spawned)
            {
                return;
            }

            try
            {
                PortraitsCache.SetDirty(preview.Pawn);
                preview.Pawn.Destroy(DestroyMode.Vanish);
            }
            catch (Exception exception)
            {
                Log.Warning("[RimWorld Debug Tools] Could not release a pawn preview: " + exception.Message);
            }
        }

        private void SelectEntry(PawnEntry entry)
        {
            if (selectedEntryKey != entry.Key)
            {
                ClearFixedPreviewCache();
            }

            selectedEntry = entry;
            selectedEntryKey = entry.Key;

            if (entry.IsFixedPawn)
            {
                selectedFixedPawnDef = entry.FixedPawnDef;
                selectedWorldPawn = null;
                selectedPawnKind = null;
                selectedPawnKinds.Clear();
            }
            else
            {
                selectedWorldPawn = entry.WorldPawn;
                selectedFixedPawnDef = null;
                selectedPawnKinds = GetMatchingPawnKinds(selectedWorldPawn);

                selectedPawnKind = selectedWorldPawn.kindDef;
                if (selectedPawnKind == null || !selectedPawnKinds.Contains(selectedPawnKind))
                {
                    selectedPawnKind = selectedPawnKinds.FirstOrDefault();
                }
            }
        }

        private void ClearSelection()
        {
            selectedEntry = null;
            selectedEntryKey = null;
            selectedWorldPawn = null;
            selectedPawnKind = null;
            selectedFixedPawnDef = null;
            selectedPawnKinds.Clear();
        }

        private void DrawSelectionFooter(Rect rect)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.12f, 0.12f, 0.12f, 0.98f));
            Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width);

            PawnEntry selected = selectedEntry;
            if (selected == null)
            {
                GUI.color = Color.gray;
                Text.Font = GameFont.Small;
                Widgets.Label(
                    new Rect(rect.x + 12f, rect.y + 8f, rect.width - 24f, rect.height - 16f),
                    "폰 타일을 선택하면 생성 및 배치 옵션이 표시됩니다.");
                GUI.color = Color.white;
                return;
            }

            Rect previewRect = new Rect(rect.x + 8f, rect.y + 6f, 56f, 56f);
            Widgets.DrawBoxSolid(previewRect, new Color(0.08f, 0.08f, 0.08f, 1f));

            Texture2D selectedImage = validatedTileImageKeys.Contains(selected.Key)
                ? tileImageCache.GetMemoryTexture(selected.Key)
                : null;
            if (selectedImage != null)
            {
                GUI.DrawTexture(
                    previewRect.ContractedBy(2f),
                    selectedImage,
                    ScaleMode.ScaleToFit,
                    true);
            }
            else
            {
                DrawFallbackIcon(selected, previewRect.ContractedBy(7f));
            }

            Rect detailsRect = new Rect(rect.x + 72f, rect.y + 6f, rect.width * 0.34f, rect.height - 12f);
            Text.Font = GameFont.Small;
            Widgets.Label(
                new Rect(detailsRect.x, detailsRect.y, detailsRect.width, 22f),
                selected.DisplayName);

            Text.Font = GameFont.Tiny;
            GUI.color = Color.gray;
            Widgets.Label(
                new Rect(detailsRect.x, detailsRect.y + 24f, detailsRect.width, 18f),
                selected.DefName + " · " + selected.ModDisplayName);
            GUI.color = Color.white;

            if (selected.IsFixedPawn)
            {
                Rect generateRect = new Rect(rect.xMax - 182f, rect.y + 12f, 170f, rect.height - 24f);
                if (!FixedPawnOptionalApi.IsAvailable)
                {
                    GUI.color = Color.gray;
                    Widgets.Label(generateRect, "Fixed Pawn Generate 필요");
                    GUI.color = Color.white;
                }
                else if (Widgets.ButtonText(generateRect, "고정 폰 생성 및 배치"))
                {
                    GenerateSelectedFixedPawn();
                }

                return;
            }

            Rect kindRect = new Rect(
                rect.x + rect.width * 0.40f,
                rect.y + 12f,
                rect.width * 0.34f,
                rect.height - 24f);

            string kindLabel = selectedPawnKind == null
                ? "PawnKindDef 없음"
                : selectedPawnKind.defName + " 선택";

            if (Widgets.ButtonText(kindRect, kindLabel) && selectedPawnKinds.Count > 0)
            {
                OpenPawnKindMenu();
            }

            Rect spawnRect = new Rect(rect.xMax - 144f, rect.y + 12f, 132f, rect.height - 24f);
            if (Widgets.ButtonText(spawnRect, "생성 및 배치") && selectedPawnKind != null)
            {
                SpawnSelectedWorldPawn();
            }
        }

        private List<PawnKindDef> GetMatchingPawnKinds(Pawn pawn)
        {
            if (pawn == null || pawn.def == null)
            {
                return new List<PawnKindDef>();
            }

            return DefDatabase<PawnKindDef>.AllDefs
                .Where(kind => kind != null && kind.race == pawn.def)
                .OrderBy(kind => kind.modContentPack == null ? string.Empty : kind.modContentPack.Name,
                    StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(kind => kind.defName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private void OpenPawnKindMenu()
        {
            List<FloatMenuOption> options = selectedPawnKinds
                .Select(kind => new FloatMenuOption(
                    kind.defName + " — " + kind.LabelCap,
                    delegate { selectedPawnKind = kind; }))
                .ToList();

            Find.WindowStack.Add(new FloatMenu(options, "생성 종류 선택"));
        }

        private void SpawnSelectedWorldPawn()
        {
            Pawn pawn = selectedWorldPawn;
            PawnKindDef kind = selectedPawnKind;
            Map map = Find.CurrentMap;

            if (pawn == null || kind == null || map == null)
            {
                return;
            }

            IntVec3 cell = Verse.UI.MouseCell();
            if (!cell.InBounds(map))
            {
                Messages.Message("맵 안쪽의 셀을 선택하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            PawnGenerationRequest request = new PawnGenerationRequest(
                kind,
                pawn.Faction,
                PawnGenerationContext.NonPlayer,
                null,
                false,
                false,
                false,
                true,
                false,
                1f,
                false,
                true,
                false,
                true,
                true,
                false,
                false,
                false,
                false,
                0f,
                0f,
                null,
                1f,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                null,
                false,
                false,
                false,
                false,
                null,
                null,
                null,
                null,
                null,
                0f,
                DevelopmentalStage.Adult,
                null,
                null,
                null,
                false,
                false,
                false,
                -1,
                0,
                false);

            Find.MainTabsRoot.ToggleTab(null, false);
            PawnGenerator.RedressPawn(pawn, request);
            GenSpawn.Spawn(pawn, cell, map, WipeMode.Vanish);
            pawn.Rotation = Rot4.South;
            DebugTools.curTool = null;

            ClearSelection();
            filtersDirty = true;

            Messages.Message(
                pawn.LabelShort + " 생성 및 배치 완료",
                MessageTypeDefOf.PositiveEvent,
                false);
        }

        private void GenerateSelectedFixedPawn()
        {
            Def def = selectedFixedPawnDef;
            Map map = Find.CurrentMap;

            if (def == null || map == null || !FixedPawnOptionalApi.IsAvailable)
            {
                return;
            }

            IntVec3 cell = Verse.UI.MouseCell();
            if (!cell.InBounds(map))
            {
                Messages.Message("맵 안쪽의 셀을 선택하세요.", MessageTypeDefOf.RejectInput, false);
                return;
            }

            Pawn pawn = FixedPawnOptionalApi.GeneratePawn(def, true);
            if (pawn == null)
            {
                Messages.Message(
                    "Fixed Pawn Generate에서 폰을 생성하지 못했습니다.",
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            if (pawn.Spawned && pawn.Map == map)
            {
                Messages.Message(
                    pawn.LabelShort + "은(는) 이미 현재 지도에 존재합니다.",
                    MessageTypeDefOf.RejectInput,
                    false);
                return;
            }

            Find.MainTabsRoot.ToggleTab(null, false);
            bool placed = GenPlace.TryPlaceThing(pawn, cell, map, ThingPlaceMode.Near);
            DebugTools.curTool = null;

            ClearSelection();
            filtersDirty = true;

            Messages.Message(
                placed
                    ? pawn.LabelShort + " 생성 및 배치 완료"
                    : pawn.LabelShort + " 배치에 실패했습니다.",
                placed ? MessageTypeDefOf.PositiveEvent : MessageTypeDefOf.RejectInput,
                false);
        }

        private static bool ContainsIgnoreCase(string value, string search)
        {
            return !string.IsNullOrEmpty(value) &&
                value.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private enum ListFilter
        {
            All,
            WorldPawns,
            FixedPawns
        }

        private sealed class PawnEntry
        {
            private PawnEntry(Pawn worldPawn, Def fixedPawnDef, ModContentPack mod)
            {
                WorldPawn = worldPawn;
                FixedPawnDef = fixedPawnDef;
                SourceMod = mod;
            }

            internal Pawn WorldPawn { get; private set; }
            internal Def FixedPawnDef { get; private set; }
            internal ModContentPack SourceMod { get; private set; }
            internal bool IsFixedPawn { get { return FixedPawnDef != null; } }

            internal string ModKey
            {
                get { return SourceMod == null ? "__unknown_mod__" : SourceMod.PackageId; }
            }

            internal string ModPackageId
            {
                get { return SourceMod == null ? string.Empty : SourceMod.PackageId; }
            }

            internal string ModDisplayName
            {
                get
                {
                    if (SourceMod == null)
                    {
                        return "알 수 없는 모드";
                    }

                    return string.IsNullOrWhiteSpace(SourceMod.Name)
                        ? SourceMod.FolderName
                        : SourceMod.Name;
                }
            }

            internal string DisplayName
            {
                get
                {
                    if (IsFixedPawn)
                    {
                        return FixedPawnDef.defName;
                    }

                    return WorldPawn == null ? "알 수 없는 폰" : WorldPawn.LabelShort;
                }
            }

            internal string DefName
            {
                get
                {
                    if (IsFixedPawn)
                    {
                        return FixedPawnDef.defName;
                    }

                    if (WorldPawn == null || WorldPawn.def == null)
                    {
                        return string.Empty;
                    }

                    return WorldPawn.kindDef == null
                        ? WorldPawn.def.defName
                        : WorldPawn.kindDef.defName;
                }
            }

            internal string Key
            {
                get
                {
                    if (IsFixedPawn)
                    {
                        return "fixed:" + ModKey + ":" + FixedPawnDef.defName;
                    }

                    return "world:" + (WorldPawn == null ? string.Empty : WorldPawn.ThingID);
                }
            }

            internal static PawnEntry ForWorldPawn(Pawn pawn)
            {
                ModContentPack mod = pawn.kindDef != null
                    ? pawn.kindDef.modContentPack
                    : (pawn.def == null ? null : pawn.def.modContentPack);
                return new PawnEntry(pawn, null, mod);
            }

            internal static PawnEntry ForFixedPawn(Def def)
            {
                return new PawnEntry(null, def, def == null ? null : def.modContentPack);
            }
        }

        private sealed class ModGroup
        {
            internal ModGroup(string key, string name, string packageId, int count)
            {
                Key = key;
                Name = name;
                PackageId = packageId;
                Count = count;
            }

            internal string Key { get; private set; }
            internal string Name { get; private set; }
            internal string PackageId { get; private set; }
            internal int Count { get; private set; }
        }

        private sealed class PreviewEntry
        {
            internal PreviewEntry(Pawn pawn, bool owned)
            {
                Pawn = pawn;
                Owned = owned;
            }

            internal Pawn Pawn { get; private set; }
            internal bool Owned { get; private set; }
        }
    }

    /// <summary>
    /// Reflection-only bridge. Fixed Pawn Generate is optional and is never a build-time reference.
    /// </summary>
    internal static class FixedPawnOptionalApi
    {
        private const string DefTypeName = "FixedPawnGenerate.FixedPawnDef";
        private const string UtilityTypeName = "FixedPawnGenerate.FixedPawnUtility";

        private static bool searched;
        private static Type defType;
        private static Type utilityType;
        private static MethodInfo generateMethod;
        private static PropertyInfo managerProperty;
        private static PropertyInfo currentDefProperty;
        private static FieldInfo uniqueField;
        private static FieldInfo pawnKindField;
        private static FieldInfo raceField;
        private static MethodInfo managerGetPawn;

        internal static bool IsAvailable
        {
            get
            {
                EnsureInitialized();
                return defType != null && generateMethod != null;
            }
        }

        private static void EnsureInitialized()
        {
            if (searched)
            {
                return;
            }

            searched = true;
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (defType == null)
                {
                    defType = assembly.GetType(DefTypeName, false);
                }

                if (utilityType == null)
                {
                    utilityType = assembly.GetType(UtilityTypeName, false);
                }
            }

            if (defType == null || utilityType == null)
            {
                return;
            }

            BindingFlags publicStatic = BindingFlags.Public | BindingFlags.Static;
            BindingFlags publicInstance = BindingFlags.Public | BindingFlags.Instance;

            generateMethod = utilityType.GetMethod(
                "GenerateFixedPawnWithDef",
                publicStatic,
                null,
                new Type[] { defType, typeof(bool) },
                null);

            managerProperty = utilityType.GetProperty("Manager", publicStatic);
            currentDefProperty = utilityType.GetProperty("CurPawnDef", publicStatic);
            uniqueField = defType.GetField("isUnique", publicInstance);
            pawnKindField = defType.GetField("pawnKind", publicInstance);
            raceField = defType.GetField("race", publicInstance);

            if (managerProperty != null)
            {
                Type managerType = managerProperty.PropertyType;
                managerGetPawn = managerType.GetMethod(
                    "GetPawn",
                    publicInstance,
                    null,
                    new Type[] { defType },
                    null);
            }
        }

        internal static IEnumerable<Def> GetDefinitions()
        {
            if (!IsAvailable)
            {
                return Enumerable.Empty<Def>();
            }

            List<Def> result = new List<Def>();
            foreach (ModContentPack mod in LoadedModManager.RunningModsListForReading)
            {
                if (mod == null)
                {
                    continue;
                }

                foreach (Def def in mod.AllDefs)
                {
                    if (def != null && defType.IsInstanceOfType(def))
                    {
                        result.Add(def);
                    }
                }
            }

            return result
                .OrderBy(def => def.modContentPack == null ? string.Empty : def.modContentPack.Name,
                    StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(def => def.defName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        internal static bool IsUnique(Def def)
        {
            EnsureInitialized();
            if (def == null || uniqueField == null)
            {
                return false;
            }

            try
            {
                return (bool)uniqueField.GetValue(def);
            }
            catch
            {
                return false;
            }
        }

        internal static PawnKindDef GetPawnKind(Def def)
        {
            EnsureInitialized();
            if (def == null || pawnKindField == null)
            {
                return null;
            }

            try
            {
                return pawnKindField.GetValue(def) as PawnKindDef;
            }
            catch
            {
                return null;
            }
        }

        internal static ThingDef GetRace(Def def)
        {
            EnsureInitialized();
            if (def == null || raceField == null)
            {
                return null;
            }

            try
            {
                return raceField.GetValue(def) as ThingDef;
            }
            catch
            {
                return null;
            }
        }

        internal static Pawn GetExistingPawn(Def def)
        {
            EnsureInitialized();
            if (def == null || managerProperty == null || managerGetPawn == null)
            {
                return null;
            }

            try
            {
                object manager = managerProperty.GetValue(null, null);
                return manager == null
                    ? null
                    : managerGetPawn.Invoke(manager, new object[] { def }) as Pawn;
            }
            catch (Exception exception)
            {
                Log.Warning("[RimWorld Debug Tools] Could not read Fixed Pawn Generate manager: " + exception.Message);
                return null;
            }
        }

        internal static Pawn GeneratePreviewPawn(Def def, out bool owned)
        {
            owned = false;
            if (def == null || !IsAvailable)
            {
                return null;
            }

            if (IsUnique(def))
            {
                Pawn existing = GetExistingPawn(def);
                if (existing != null)
                {
                    return existing;
                }
            }

            Pawn preview = InvokeGenerator(def, false);
            owned = preview != null && !preview.Spawned;
            return preview;
        }

        internal static Pawn GeneratePawn(Def def, bool addToManager)
        {
            return def == null || !IsAvailable ? null : InvokeGenerator(def, addToManager);
        }

        private static Pawn InvokeGenerator(Def def, bool addToManager)
        {
            object previousDef = null;
            bool restoreContext = currentDefProperty != null;

            try
            {
                if (restoreContext)
                {
                    previousDef = currentDefProperty.GetValue(null, null);
                }

                return generateMethod.Invoke(null, new object[] { def, addToManager }) as Pawn;
            }
            catch (TargetInvocationException exception)
            {
                Exception reason = exception.InnerException ?? exception;
                Log.Error("[RimWorld Debug Tools] Fixed Pawn Generate call failed: " + reason);
                return null;
            }
            catch (Exception exception)
            {
                Log.Error("[RimWorld Debug Tools] Could not call Fixed Pawn Generate: " + exception);
                return null;
            }
            finally
            {
                if (restoreContext)
                {
                    try
                    {
                        currentDefProperty.SetValue(null, previousDef, null);
                    }
                    catch (Exception exception)
                    {
                        Log.Warning("[RimWorld Debug Tools] Could not restore Fixed Pawn Generate context: " + exception.Message);
                    }
                }
            }
        }
    }
}
