using System;
using HarmonyLib;
using System.Collections.Generic;

namespace LiquidLibrary
{
    [HarmonyPatch(typeof(ChemicalHelper), nameof(ChemicalHelper.HandleTemperatureReaction))]
    public static class LiquidReactionHandler
    {
        internal static bool mod_skip_allowed = true;
        internal static HashSet<string> skip_overrides = [];

        // As of yet, this is not reset ever
        internal static HashSet<GameItem> active_items = [];

        /// <summary>
        /// Determines the difference threshold at which a container's temperature is considered the same as another temperature
        /// </summary>
        public static double temp_epsilon = 0.1;

        /// <summary>
        /// Modifying this value does not modify the temperature used by the game except ambient temperature drop
        /// </summary>
        public static double ambient_temperature = ChemicalHelper.AMBIENT_TEMPERATURE;
        public static double ambient_cooling_factor = 0.05;

        public static List<GenericLiquidReaction> registered_reactions = [];
        // Hashset is only used to prevent mods from accidentally registering a mod multiple times
        private static readonly HashSet<GenericLiquidReaction> reaction_hashset = [];

        internal static ModLog log;

        /// <summary>
        /// Disables skipping settled reactions. Only enable this if your reactions may have to continue running even if no tags were changed.
        /// </summary>
        public static void EnableReactionSkipOverride(string modID)
        {
            skip_overrides.Add(modID);
            mod_skip_allowed = false;
        }

        /// <summary>
        /// Removes your mod from the list of mods that disable reaction skipping.
        /// </summary>
        public static void DisableReactionSkipOverride(string modID)
        {
            skip_overrides.Remove(modID);
            mod_skip_allowed = skip_overrides.Count == 0;
        }

        public static void RegisterReaction(GenericLiquidReaction reaction)
        {
            if (reaction_hashset.Contains(reaction))
            {
                log.Warning(string.Format("Attempted to register a reaction that was already registered. Reaction identifier: {0}",
                    reaction.reaction_id));
                return;
            }
            
            registered_reactions.Add(reaction);
            reaction_hashset.Add(reaction);
        }

        public static void RegisterReactions(params GenericLiquidReaction[] reactions)
        {
            foreach (GenericLiquidReaction reaction in reactions)
            {
                RegisterReaction(reaction);
            }
        }


        /// <summary>
        /// Removes a reaction from the list of registered reactions. Avoid using this except for cleanup when a mod is disabled as it takes longer for each registered reaction.
        /// </summary>
        public static void RemoveReaction(GenericLiquidReaction reaction)
        {
            if (!reaction_hashset.Contains(reaction))
            {
                log.Warning(string.Format("Attempted to remove a reaction that was not registered. Reaction identifier: {0}",
                    reaction.reaction_id));
                return;
            }

            // O(n) operation, could take a long time when there are a lot of reactions registered
            registered_reactions.Remove(reaction);
            reaction_hashset.Remove(reaction);
        }

        /// <summary>
        /// Removes a list of registered reactions.
        /// </summary>
        public static void RemoveReactions(params GenericLiquidReaction[] reactions)
        {
            foreach (GenericLiquidReaction reaction in reactions)
            {
                RemoveReaction(reaction);
            }
        }

        static void Postfix(GameItem container)
        {
            ProcessReactions(container, registered_reactions, true);
        }

        private static void CustomAmbientTempDrop(GameItem container, ref double container_temp, int total_contents)
        {
            if (container.IsTag("HEATING_TAG"))
            {
                container.DisableTag("HEATING_TAG", true);
                return;
            }

            if (Math.Abs(container_temp - ambient_temperature) < temp_epsilon) return;

            double exp = ambient_cooling_factor / (Math.Sqrt(total_contents) + 11);
            container_temp = ambient_temperature + (container_temp - ambient_temperature) * Math.Exp(-exp * 125);
        }

        /// <summary>
        /// Processes a list of reactions for a container
        /// </summary>
        /// <returns>true if any of the reactions made a change that required an update to the sprite of the container</returns>
        public static bool ProcessReactions(GameItem container, List<GenericLiquidReaction> reactions, bool is_one_second_update = false)
        {
            // Terminates execution if this process is the normal reaction process, no mods override reaction skipping or the user has overriden mods that disable it,
            // the user has enabled reaction skipping, and the container is not in the list of active liquid containers.
            if (is_one_second_update && (mod_skip_allowed || ModEntry.mod_reaction_override.Value)
                && ModEntry.reaction_skip.Value && !active_items.Contains(container))
            {
                return false;
            }

            active_items.Remove(container);

            int capacity = container.ReadTagInt("LIQUID_CONTAINER_CAPACITY");

            // This call takes the majority of the time when reactions are settled.
            // The number of liquids added will likely be the bottleneck for performance given containers are settled at most times.
            (Dictionary<Liquid, int> initial_contents, int total_contents) = ModLiquidLibrary.GetLiquidPartsInfo(container);
            Dictionary<Liquid, int> container_contents = [];

            double container_temp = container.ReadTagDouble("CONTAINER_TEMP_TAG");
            double initial_temp = container_temp;

            if (is_one_second_update) CustomAmbientTempDrop(container, ref container_temp, total_contents);

            int must_update = 0;
            foreach (GenericLiquidReaction reaction in reactions)
            {
                if (!(reaction.OnProcessReactionEarly?.Invoke(container, capacity, total_contents, container_contents, initial_contents, container_temp) ?? true)) continue;

                must_update += reaction.OnProcessReaction?.Invoke(container, capacity, ref total_contents, ref container_contents, initial_contents, ref container_temp) ?? 0;
                must_update += reaction.OnProcessReactionLate?.Invoke(container, capacity, ref total_contents, ref container_contents, initial_contents, ref container_temp) ?? 0;
            }
            
            // When reactions occur, this takes ~1-2 orders of magnitude longer than the rest of the function
            ModLiquidLibrary.SetContainerContentsNoRemove(container, container_contents);
            if (Math.Abs(container_temp - initial_temp) > temp_epsilon) container.ModifyTag("CONTAINER_TEMP_TAG", (tag) => tag.SetDouble(container_temp), true);

            if (must_update > 0)
            {
                WaterFeatureHelper.OnLiquidChanged(container, WaterFeatureHelper.GetWaterFeature(container).IsExposed());
                return true;
            }

            return false;
        }
    }

    // Detects when tags of liquid containers change and wakes them up
    [HarmonyPatch(typeof(GameItem), nameof(GameItem.ModifyTag), [typeof(string), typeof(Action<TagState>), typeof(bool)])]
    internal static class TagChangeSensor
    {
        static void Postfix(GameItem __instance)
        {
            if (__instance.IsTag("LIQUID_CONTAINER_TAG") && (__instance is not GameItemElement || !((GameItemElement) __instance).IsDestroyed()))
                LiquidReactionHandler.active_items.Add(__instance);
        }
    }

    // Skips vanilla ambient temperature drop in favor of one with an epsilon value
    [HarmonyPatch(typeof(ChemicalHelper), nameof(ChemicalHelper.HandleAmbientTempDrop))]
    internal static class AmbientTempDrop
    {
        static bool Prefix()
        {
            return false;
        }
    }

    // Benchmarking code that I didn't want to completely get rid of
    // [HarmonyPatch(typeof(EmporiumEntry), "Update")]
    // internal static class Test
    // {
    //     private static Stopwatch stopwatch;
    //     public static double timer;
    //     static bool Prefix()
    //     {
    //         EmporiumEntry.Instance.Validate(false);
    //         if (StoreUIManager.Instance.hoveringStoreUI) EmporiumEntry.Instance.DisableAllHandlersExceptDrag();
    //         else if (DebugOwnershipToggleMode.Instance != null) EmporiumEntry.Instance.DisableAllHandlers();
    //         else EmporiumEntry.Instance.EnableAllHandlers();

    //         timer += Time.deltaTime;
    //         if (timer >= 1)
    //         {
    //             timer -= 1;

    //             stopwatch = Stopwatch.StartNew();

    //             EmporiumEntry.Instance.OneSecPrefixFunction();
    //             foreach (GameItem gameItem in EmporiumEntry.Instance.GetAllItems())
    //             {
    //                 if (gameItem != null && gameItem.onOneSecondItemFunc != null)
    //                 {
    //                     gameItem.onOneSecondItemFunc(gameItem, gameItem.parentInventory, null);
    //                 }
    //             }
    //             foreach (GameItem gameItem2 in HiddenStashHelper.GetParkedItems())
    //             {
    //                 if (gameItem2 != null && gameItem2.onOneSecondItemFunc != null)
    //                 {
    //                     gameItem2.onOneSecondItemFunc(gameItem2, gameItem2.parentInventory, null);
    //                 }
    //             }

    //             ModEntry.log.Log("Update took " + (stopwatch.ElapsedTicks * 1e-4).ToString() + " ms");
    //         }

    //         return false;
    //     }
    // }
}