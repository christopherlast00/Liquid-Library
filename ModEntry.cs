namespace LiquidLibrary
{
    internal class ModEntry : IMod
    {
        public static readonly string modID = "liquid_library";

        internal static ModLog log;
        internal static ModConfig config;

        internal static ConfigEntry<bool> reaction_skip;
        internal static ConfigEntry<bool> mod_reaction_override;

        public void Init(ModManifest manifest)
        {
            log = new ModLog(manifest);
            AdvancedLiquid.log = log;
            ModLiquidLibrary.log = log;
            LiquidReactionHandler.log = log;
            GenericLiquidReaction.log = log;

            config = ModConfig.For(modID);
            reaction_skip = config.Define("reaction_skip", true, "", () => "Skip Settled Reactions",
                () => "Skips reactions for containers that have not changed since the last reaction. May be unstable or conflict with other mods.");
            mod_reaction_override = config.Define("mod_reaction_override", false, "", () => "Override Mod Skip Disables",
                () => "Overrides mods that disable the reaction skip internally. Changes nothing if Skip Settled Reactions is disabled. This should almost always be disabled.");

            ModLiquidLibrary.Init();

            ChemicalHelper.SkipSettledReactions = false;
            log.Log("Disabled vanilla reaction skipping");
        }

        public void OnEnable() {}
        public void OnDisable()
        {
            config.Save();
        }
    }
}