using System;
using System.Collections.Generic;
using System.Net.Mime;

namespace LiquidLibrary
{
    public class GenericLiquidReaction()
    {
        internal static ModLog log;

        /// <summary>
        /// The ID of the reaction, used for debugging purposes.
        /// </summary>
        public readonly string reaction_id;

        /// <summary>
        /// Called before processing a reaction. Returns true to proceed with the reaction and false to cancel it.
        /// Refer to GenericLiquidReaction.ProcessReaction for the parameters provided.
        /// </summary>
        public Func<GameItem, int, int, Dictionary<Liquid, int>, Dictionary<Liquid, int>, double , bool> OnProcessReactionEarly;


        // Ugly, but its the easiest way I found to add reference parameters to the variable type
        public delegate int ProcessReaction(GameItem container, int capacity, ref int total_contents,
            ref Dictionary<Liquid, int> container_contents, Dictionary<Liquid, int> initial_contents, ref double container_temp);

        /// <summary>
        /// Called when processing a reaction.
        /// All modifications to liquid counts should happen to the references provided to increase performance and for accurate data for following reactions.
        /// Refer to GenericLiquidReaction.ProcessReaction for the parameters provided.
        /// </summary>
        /// <returns> 1 if any changes were made that require the container's sprite to be updated, otherwise 0 </returns>
        public ProcessReaction OnProcessReaction;

        /// <summary>
        /// Called after the main processing of the reaction. Returns 1 if a change was made that requires the container's sprite to change, otherwise 0.
        /// Refer to GenericLiquidReaction.ProcessReaction for the parameters provided.
        /// </summary>
        public ProcessReaction OnProcessReactionLate;

        public delegate int GetLiquidContentType(Dictionary<Liquid, int> container_contents, Dictionary<Liquid, int> initial_contents, Liquid liquid);
        public static int GetLiquidContent(Dictionary<Liquid, int> container_contents, Dictionary<Liquid, int> initial_contents, Liquid liquid)
        {
            if (container_contents.TryGetValue(liquid, out int content)) return content;
            return initial_contents[liquid];
        }

        public delegate void ChangeLiquidContentType(ref Dictionary<Liquid, int> container_contents, Dictionary<Liquid, int> initial_contents, Liquid liquid, int diff);
        public static void ChangeLiquidContent(ref Dictionary<Liquid, int> container_contents, Dictionary<Liquid, int> initial_contents, Liquid liquid, int diff)
        {
            if (!container_contents.ContainsKey(liquid)) container_contents.Add(liquid, initial_contents[liquid]);
            container_contents[liquid] += diff;
        }

        public delegate void SetLiquidContentType(ref Dictionary<Liquid, int> container_contents, Liquid liquid, int content);
        public static void SetLiquidContent(ref Dictionary<Liquid, int> container_contents, Liquid liquid, int content)
        {
            container_contents[liquid] = content;
        }

        public GenericLiquidReaction(string reaction_identifier) : this()
        {
            reaction_id = reaction_identifier;
        }
    }
}