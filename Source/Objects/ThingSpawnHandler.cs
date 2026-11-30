using RimWorld;
using Verse;

namespace Lilly.RimWorldDebugTools.Objects
{
    /// <summary>
    /// Validation and immediate spawning for non-item ThingDefs.
    /// Item stacks use SpawnBatchQueue so stack limits and frame budgets are respected.
    /// </summary>
    public static class ThingSpawnHandler
    {
        public static AcceptanceReport CanPlace(
            ThingDef definition,
            ThingDef stuff,
            IntVec3 cell,
            Rot4 rotation,
            Map map)
        {
            if (definition == null || map == null)
            {
                return new AcceptanceReport("생성할 객체 또는 맵을 찾을 수 없습니다.");
            }

            if (!cell.InBounds(map))
            {
                return new AcceptanceReport("맵 안쪽의 셀을 선택하세요.");
            }

            if (cell.Fogged(map))
            {
                return new AcceptanceReport("안개가 걷힌 셀을 선택하세요.");
            }

            if (definition.category == ThingCategory.Item)
            {
                return AcceptanceReport.WasAccepted;
            }

            if (!GenSpawn.CanSpawnAt(definition, cell, map, rotation, false))
            {
                return new AcceptanceReport("이 위치에는 해당 객체를 배치할 수 없습니다.");
            }

            if (definition.MadeFromStuff &&
                (stuff == null || !stuff.IsStuff || !stuff.stuffProps.CanMake(definition)))
            {
                return new AcceptanceReport("선택한 재료로 이 객체를 만들 수 없습니다.");
            }

            if (definition.PlaceWorkers != null)
            {
                foreach (PlaceWorker worker in definition.PlaceWorkers)
                {
                    AcceptanceReport report =
                        worker.AllowsPlacing(definition, cell, rotation, map, null, null);

                    if (!report.Accepted)
                    {
                        return report;
                    }
                }
            }

            return AcceptanceReport.WasAccepted;
        }

        public static bool TrySpawn(
            ThingDef definition,
            ThingDef stuff,
            IntVec3 cell,
            Rot4 rotation,
            Map map,
            QualityCategory? quality)
        {
            AcceptanceReport report = CanPlace(definition, stuff, cell, rotation, map);
            if (!report.Accepted)
            {
                Messages.Message(
                    report.Reason,
                    MessageTypeDefOf.RejectInput,
                    false);
                return false;
            }

            if (definition.category == ThingCategory.Item)
            {
                return false;
            }

            Thing thing = ThingMaker.MakeThing(definition, stuff);
            CompQuality qualityComp = thing.TryGetComp<CompQuality>();
            if (qualityComp != null && quality.HasValue)
            {
                qualityComp.SetQuality(
                    quality.Value,
                    new ArtGenerationContext?(ArtGenerationContext.Outsider));
            }

            if (thing.def.CanHaveFaction)
            {
                thing.SetFactionDirect(Faction.OfPlayer);
            }

            Thing spawned = GenSpawn.Spawn(
                thing,
                cell,
                map,
                rotation,
                WipeMode.Vanish,
                false,
                false);

            if (spawned == null)
            {
                Messages.Message(
                    "객체 생성에 실패했습니다.",
                    MessageTypeDefOf.RejectInput,
                    false);
                return false;
            }

            if (definition.PlaceWorkers != null)
            {
                foreach (PlaceWorker worker in definition.PlaceWorkers)
                {
                    worker.PostPlace(map, definition, cell, rotation);
                }
            }

            Messages.Message(
                definition.LabelCap + " 생성 완료",
                MessageTypeDefOf.PositiveEvent,
                false);

            return true;
        }
    }
}
