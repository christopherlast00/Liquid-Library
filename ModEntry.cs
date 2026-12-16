namespace LiquidLibrary
{
    public class ModEntry : IMod
    {
        public static readonly string modID = "liquid_library";
        private static ModLog log;
        public void Init(ModManifest manifest)
        {
            log = new ModLog(manifest);
            AdvancedLiquid.log = log;
            ModLiquidLibrary.log = log;
            LiquidReactionHandler.log = log;
            GenericLiquidReaction.log = log;

            ChemicalHelper.SkipSettledReactions = false;
            log.Log("Disabled skipping settled reactions");
        }

        public void OnEnable() {}
        public void OnDisable() {}
    }
}