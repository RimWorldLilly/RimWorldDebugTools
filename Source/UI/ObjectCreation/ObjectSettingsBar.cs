using System.Collections.Generic;
using RimWorld;
using UnityEngine;
using Verse;

namespace Lilly.RimWorldDebugTools.UI.ObjectCreation
{
    /// <summary>
    /// Fixed bottom row for settings that apply to the currently selected ThingDef.
    /// </summary>
    public static class ObjectSettingsBar
    {
        private const int MaximumRequestedCount = 100000000;

        private static readonly QualityCategory[] QualityChoices =
        {
            QualityCategory.Awful,
            QualityCategory.Poor,
            QualityCategory.Normal,
            QualityCategory.Good,
            QualityCategory.Excellent,
            QualityCategory.Masterwork,
            QualityCategory.Legendary
        };

        public static void Draw(
            Rect rect,
            ThingDef selectedDef,
            ThingDef selectedStuff,
            System.Action<ThingDef> onStuffSelected,
            QualityCategory selectedQuality,
            System.Action<QualityCategory> onQualitySelected,
            System.Action<ThingDef, ThingDef, int, QualityCategory?> onPlace,
            ref int stackCount,
            ref string stackCountBuffer)
        {
            Widgets.DrawBoxSolid(rect, new Color(0.14f, 0.14f, 0.14f, 1f));
            Widgets.DrawLineHorizontal(rect.x, rect.y, rect.width, new Color(0.35f, 0.35f, 0.35f, 1f));

            if (selectedDef == null)
            {
                Text.Font = GameFont.Small;
                Widgets.Label(
                    new Rect(rect.x + 10f, rect.y + 5f, rect.width - 20f, rect.height - 10f),
                    "객체 목록에서 생성할 객체를 선택하세요.");
                return;
            }

            const float placeButtonWidth = 92f;
            const float rightMargin = 10f;
            float placeButtonX = rect.xMax - placeButtonWidth - rightMargin;
            float controlsRight = placeButtonX - 8f;
            float x = rect.x + 10f;
            float y = rect.y + 8f;
            float controlHeight = 30f;

            Text.Font = GameFont.Small;
            Widgets.Label(new Rect(x, y, 78f, controlHeight), "선택 객체");
            x += 78f;

            float nameWidth = Mathf.Min(190f, rect.width * 0.2f);
            Widgets.Label(
                new Rect(x, y, nameWidth, controlHeight),
                selectedDef.LabelCap.ToString());
            x += nameWidth + 12f;

            if (selectedDef.MadeFromStuff)
            {
                List<ThingDef> allowedStuffs =
                    new List<ThingDef>(GenStuff.AllowedStuffsFor(selectedDef, TechLevel.Undefined, false));

                if (allowedStuffs.Count > 0)
                {
                    if (selectedStuff == null || !allowedStuffs.Contains(selectedStuff))
                    {
                        selectedStuff = GenStuff.DefaultStuffFor(selectedDef);
                        onStuffSelected?.Invoke(selectedStuff);
                    }

                    Widgets.Label(new Rect(x, y, 44f, controlHeight), "재료");
                    x += 44f;

                    float stuffWidth = Mathf.Min(180f, Mathf.Max(100f, rect.width * 0.18f));
                    string stuffLabel = selectedStuff == null
                        ? "재료 선택"
                        : selectedStuff.LabelCap.ToString();

                    if (Widgets.ButtonText(
                        new Rect(x, y, stuffWidth, controlHeight),
                        stuffLabel,
                        true,
                        true,
                        true,
                        TextAnchor.MiddleCenter))
                    {
                        List<FloatMenuOption> options = new List<FloatMenuOption>();
                        foreach (ThingDef localStuff in allowedStuffs)
                        {
                            ThingDef stuff = localStuff;
                            options.Add(new FloatMenuOption(
                                stuff.LabelCap.ToString(),
                                delegate { onStuffSelected?.Invoke(stuff); }));
                        }

                        Find.WindowStack.Add(new FloatMenu(options));
                    }

                    x += stuffWidth + 16f;
                }
            }

            if (selectedDef.HasComp(typeof(CompQuality)))
            {
                Widgets.Label(new Rect(x, y, 44f, controlHeight), "품질");
                x += 44f;

                float qualityWidth = Mathf.Min(150f, Mathf.Max(112f, rect.width * 0.14f));
                if (Widgets.ButtonText(
                    new Rect(x, y, qualityWidth, controlHeight),
                    selectedQuality.GetLabel(),
                    true,
                    true,
                    true,
                    TextAnchor.MiddleCenter))
                {
                    List<FloatMenuOption> options = new List<FloatMenuOption>();
                    foreach (QualityCategory localQuality in QualityChoices)
                    {
                        QualityCategory quality = localQuality;
                        options.Add(new FloatMenuOption(
                            quality.GetLabel(),
                            delegate { onQualitySelected?.Invoke(quality); }));
                    }

                    Find.WindowStack.Add(new FloatMenu(options));
                }

                x += qualityWidth + 16f;
            }

            if (selectedDef.category == ThingCategory.Item && selectedDef.stackLimit > 1)
            {
                Widgets.Label(new Rect(x, y, 44f, controlHeight), "수량");
                x += 44f;

                float sliderWidth = Mathf.Max(70f, controlsRight - x - 115f);
                Rect sliderRect = new Rect(x, y + 4f, sliderWidth, 22f);

                stackCount = Mathf.Clamp(stackCount, 1, MaximumRequestedCount);
                float sliderValue = Mathf.Log10(stackCount);
                float nextSliderValue = Widgets.HorizontalSlider(
                    sliderRect,
                    sliderValue,
                    0f,
                    8f,
                    false,
                    null,
                    null,
                    null,
                    0.01f);

                if (!Mathf.Approximately(sliderValue, nextSliderValue))
                {
                    stackCount = Mathf.Clamp(
                        Mathf.RoundToInt(Mathf.Pow(10f, nextSliderValue)),
                        1,
                        MaximumRequestedCount);
                    stackCountBuffer = stackCount.ToString();
                }

                x += sliderWidth + 10f;
                Rect countRect = new Rect(x, y, 105f, controlHeight);
                Widgets.TextFieldNumeric<int>(
                    countRect,
                    ref stackCount,
                    ref stackCountBuffer,
                    1f,
                    MaximumRequestedCount);
                stackCount = Mathf.Clamp(stackCount, 1, MaximumRequestedCount);
            }

            if (Widgets.ButtonText(
                new Rect(placeButtonX, y, placeButtonWidth, controlHeight),
                "배치",
                true,
                true,
                true,
                TextAnchor.MiddleCenter))
            {
                int requestedCount = selectedDef.category == ThingCategory.Item && selectedDef.stackLimit > 1
                    ? stackCount
                    : 1;
                QualityCategory? requestedQuality = selectedDef.HasComp(typeof(CompQuality))
                    ? (QualityCategory?)selectedQuality
                    : null;
                onPlace?.Invoke(selectedDef, selectedStuff, requestedCount, requestedQuality);
            }
        }
    }
}
