using RimWorld;
using Verse;

namespace Lilly.RimWorldDebugTools.Placement
{
    /// <summary>
    /// Places item stacks over multiple game frames.
    /// Every generated Thing is capped at the item's stackLimit.
    /// </summary>
    public sealed class SpawnBatchQueue
    {
        private const int MaxStacksPerFrame = 8;
        private const int SearchRadius = 6;

        private readonly ThingDef definition;
        private readonly ThingDef stuff;
        private readonly QualityCategory? quality;
        private readonly IntVec3 center;
        private readonly Map map;
        private readonly int totalCount;

        private int remainingCount;
        private int placedCount;
        private bool finished;
        private bool cancelled;

        public bool IsRunning => !finished && !cancelled && remainingCount > 0;
        public int TotalCount => totalCount;
        public int PlacedCount => placedCount;
        public int RemainingCount => remainingCount;

        public string ProgressText =>
            placedCount.ToString("N0") + " / " + totalCount.ToString("N0");

        public SpawnBatchQueue(ThingDef definition, ThingDef stuff, int count, QualityCategory? quality, IntVec3 center, Map map)
        {
            this.definition = definition;
            this.stuff = stuff;
            this.quality = quality;
            this.center = center;
            this.map = map;

            totalCount = count < 1 ? 1 : count > 100000000 ? 100000000 : count;
            remainingCount = totalCount;
        }

        /// <summary>
        /// Attempts a small, bounded number of stacks. Called from the selected designator update.
        /// </summary>
        public void ProcessFrame()
        {
            if (!IsRunning)
            {
                return;
            }

            if (map == null || Find.CurrentMap != map)
            {
                Cancel(true);
                return;
            }

            int stacksThisFrame = 0;

            while (remainingCount > 0 && stacksThisFrame < MaxStacksPerFrame)
            {
                int stackLimit = System.Math.Max(1, definition.stackLimit);
                int stackCount = System.Math.Min(remainingCount, stackLimit);
                Thing thing = ThingMaker.MakeThing(definition, stuff);
                CompQuality qualityComp = thing.TryGetComp<CompQuality>();
                if (qualityComp != null && quality.HasValue)
                {
                    qualityComp.SetQuality(
                        quality.Value,
                        new ArtGenerationContext?(ArtGenerationContext.Outsider));
                }
                thing.stackCount = stackCount;

                int placedFromChunk = 0;
                Thing lastResult;
                bool placed = GenPlace.TryPlaceThing(
                    thing,
                    center,
                    map,
                    ThingPlaceMode.Near,
                    out lastResult,
                    (placedThing, amount) => placedFromChunk += amount,
                    candidate => candidate.InBounds(map) && !candidate.Fogged(map),
                    null,
                    SearchRadius);

                if (placedFromChunk > 0)
                {
                    remainingCount -= placedFromChunk;
                    placedCount += placedFromChunk;
                }

                if (!placed || placedFromChunk < stackCount)
                {
                    // GenPlace may merge part of a stack before it runs out of free item slots.
                    // The callback above keeps the reported count accurate in that case.
                    finished = true;
                    Messages.Message(
                        "배치 공간이 부족하여 아이템 생성이 중단되었습니다. 생성: "
                        + placedCount.ToString("N0")
                        + ", 남은 수량: "
                        + remainingCount.ToString("N0"),
                        MessageTypeDefOf.RejectInput,
                        false);
                    return;
                }

                stacksThisFrame++;
            }

            if (remainingCount <= 0)
            {
                finished = true;
                Messages.Message(
                    definition.LabelCap + " " + placedCount.ToString("N0") + "개 생성 완료",
                    MessageTypeDefOf.PositiveEvent,
                    false);
            }
        }

        public void Cancel(bool showMessage)
        {
            if (!IsRunning)
            {
                return;
            }

            cancelled = true;

            if (showMessage)
            {
                Messages.Message(
                    "아이템 대량 생성 취소. 생성: "
                    + placedCount.ToString("N0")
                    + ", 남은 수량: "
                    + remainingCount.ToString("N0"),
                    MessageTypeDefOf.NeutralEvent,
                    false);
            }
        }
    }
}
