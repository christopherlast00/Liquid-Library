using HarmonyLib;
using System.Collections.Generic;
using System.Diagnostics;

namespace LiquidLibrary
{
    [HarmonyPatch(typeof(ChemicalHelper), nameof(ChemicalHelper.HandleTemperatureReaction))]
    public static class LiquidReactionHandler
    {
        public static List<GenericLiquidReaction> registered_reactions = [];
        // Hashset is only used to prevent mods from accidentally registering a mod multiple times
        private static readonly HashSet<GenericLiquidReaction> reaction_hashset = [];

        internal static ModLog log;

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
        public static void RemoveReaction(GenericLiquidReaction reaction, bool rescan_declarations = true)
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
                RemoveReaction(reaction, false);
            }
        }

        static void Postfix(GameItem container)
        {
            ProcessReactions(container, registered_reactions);
        }

        /// <summary>
        /// Processes a list of reactions for a container
        /// </summary>
        /// <returns>true if any of the reactions made a change that requires an update to the sprites</returns>
        static bool ProcessReactions(GameItem container, List<GenericLiquidReaction> reactions)
        {
            int capacity = container.ReadTagInt("LIQUID_CONTAINER_CAPACITY");

            // This call takes the majority of the time when reactions are created efficiently. The number of liquids added will likely be the bottleneck for performance
            (Dictionary<Liquid, int> initial_contents, int total_contents) = ModLiquidLibrary.GetLiquidPartsInfo(container);
            double container_temp = container.ReadTagDouble("CONTAINER_TEMP_TAG");
            Dictionary<Liquid, int> container_contents = [];

            int must_update = 0;
            foreach (GenericLiquidReaction reaction in reactions)
            {
                if (!(reaction.OnProcessReactionEarly?.Invoke(container, capacity, total_contents, container_contents, initial_contents, container_temp) ?? true)) continue;

                must_update += reaction.OnProcessReaction?.Invoke(container, capacity, ref total_contents, ref container_contents, initial_contents, ref container_temp) ?? 0;
                must_update += reaction.OnProcessReactionLate?.Invoke(container, capacity, ref total_contents, ref container_contents, initial_contents, ref container_temp) ?? 0;
            }
            
            ModLiquidLibrary.SetContainerContentsNoRemove(container, container_contents, true);
            container.ModifyTag("CONTAINER_TEMP_TAG", (tag) => tag.SetDouble(container_temp), true);

            if (must_update > 0)
            {
                WaterFeatureHelper.OnLiquidChanged(container, WaterFeatureHelper.GetWaterFeature(container).IsExposed());
                return true;
            }

            return false;
        }
    }
}