using Lilly.RimWorldDebugTools.Objects;
using ModSpawnRequest = Lilly.RimWorldDebugTools.Objects.SpawnRequest;
using RimWorld;
using UnityEngine;
using Verse;
using Verse.Sound;

namespace Lilly.RimWorldDebugTools.Placement
{
    /// <summary>
    /// Map placement tool for spawning completed Things directly, not blueprints or frames.
    /// </summary>
    public sealed class Designator_DebugPlace : Designator_Place
    {
        private readonly ModSpawnRequest request;
        private SpawnBatchQueue itemQueue;

        public override BuildableDef PlacingDef => request.Definition;

        public override ThingStyleDef ThingStyleDefForPreview => null;

        public override ThingDef StuffDef => request.Stuff;

        public override string Label => "객체 배치: " + request.Definition.LabelCap;

        public override string Desc =>
            "유효한 맵 셀을 클릭하면 선택한 객체를 즉시 생성합니다. 우클릭 또는 Escape로 취소합니다.";

        public Designator_DebugPlace(ModSpawnRequest request)
        {
            this.request = request;

            defaultLabel = Label;
            defaultDesc = Desc;
            icon = request.Definition.uiIcon;
            iconDrawScale = 1f;
            Order = 9999f;
            tutorTag = "Lilly_DebugPlace_" + request.Definition.defName;
            mouseText = Label;
            soundSucceeded = SoundDefOf.Designate_PlaceBuilding;
        }

        public override AcceptanceReport CanDesignateCell(IntVec3 loc)
        {
            if (itemQueue != null && itemQueue.IsRunning)
            {
                return new AcceptanceReport("아이템 생성 작업이 진행 중입니다.");
            }

            if (request.Definition.category == ThingCategory.Item)
            {
                if (request.Definition.MadeFromStuff &&
                    (request.Stuff == null || !request.Stuff.IsStuff || !request.Stuff.stuffProps.CanMake(request.Definition)))
                {
                    return new AcceptanceReport("선택한 재료로 이 아이템을 만들 수 없습니다.");
                }

                if (Map == null || !loc.InBounds(Map))
                {
                    return new AcceptanceReport("맵 안쪽의 셀을 선택하세요.");
                }

                if (loc.Fogged(Map))
                {
                    return new AcceptanceReport("안개가 걷힌 셀을 선택하세요.");
                }

                return AcceptanceReport.WasAccepted;
            }

            return ThingSpawnHandler.CanPlace(
                request.Definition,
                request.Stuff,
                loc,
                placingRot,
                Map);
        }

        public override void DesignateSingleCell(IntVec3 cell)
        {
            if (request.Definition.category == ThingCategory.Item)
            {
                itemQueue = new SpawnBatchQueue(
                    request.Definition,
                    request.Stuff,
                    request.Count,
                    request.Quality,
                    cell,
                    Map);

                mouseText = Label + " (0 / " + request.Count.ToString("N0") + ")";
                return;
            }

            ThingSpawnHandler.TrySpawn(
                request.Definition,
                request.Stuff,
                cell,
                placingRot,
                Map,
                request.Quality);
        }

        public override void SelectedUpdate()
        {
            if (Map == null)
            {
                return;
            }

            IntVec3 cell = Verse.UI.MouseCell();
            if (cell.InBounds(Map))
            {
                AcceptanceReport report = CanDesignateCell(cell);
                Color ghostColor = report.Accepted
                    ? Designator_Place.CanPlaceColor
                    : Designator_Place.CannotPlaceColor;

                GhostDrawer.DrawGhostThing(
                    cell,
                    placingRot,
                    request.Definition,
                    null,
                    ghostColor,
                    AltitudeLayer.Blueprint,
                    null,
                    true,
                    request.Stuff);

                if (request.Definition.category == ThingCategory.Building)
                {
                    GenDraw.DrawInteractionCells(request.Definition, cell, placingRot);
                }

                if (request.Definition.PlaceWorkers != null)
                {
                    foreach (PlaceWorker worker in request.Definition.PlaceWorkers)
                    {
                        worker.DrawGhost(
                            request.Definition,
                            cell,
                            placingRot,
                            ghostColor,
                            null);
                    }
                }
            }

            if (itemQueue != null && itemQueue.IsRunning)
            {
                itemQueue.ProcessFrame();
                mouseText = Label + " (" + itemQueue.ProgressText + ")";
            }
        }

        public override void SelectedProcessInput(Event ev)
        {
            if (request.Definition.category == ThingCategory.Building && request.Definition.rotatable)
            {
                if (KeyBindingDefOf.Designator_RotateRight.KeyDownEvent)
                {
                    placingRot.Rotate(RotationDirection.Clockwise);
                    SoundDefOf.DragSlider.PlayOneShotOnCamera(null);
                    ev.Use();
                }
                else if (KeyBindingDefOf.Designator_RotateLeft.KeyDownEvent)
                {
                    placingRot.Rotate(RotationDirection.Counterclockwise);
                    SoundDefOf.DragSlider.PlayOneShotOnCamera(null);
                    ev.Use();
                }
            }

            base.SelectedProcessInput(ev);
        }

        public override void Deselected()
        {
            if (itemQueue != null)
            {
                itemQueue.Cancel(true);
            }

            base.Deselected();
        }
    }
}
