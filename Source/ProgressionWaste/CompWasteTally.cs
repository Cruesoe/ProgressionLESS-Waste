using Verse;

namespace ProgressionWaste
{
    public class CompProperties_WasteTally : CompProperties
    {
        public CompProperties_WasteTally()
        {
            compClass = typeof(CompWasteTally);
        }
    }

    // Filth cleaned since the pawn last packed trash
    public class CompWasteTally : ThingComp
    {
        public int tally;

        public bool CanPack => ProgressionWasteMod.Settings.generateTrash && tally >= ProgressionWasteMod.Settings.packAfter;

        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref tally, "wasteTally");
        }
    }
}
