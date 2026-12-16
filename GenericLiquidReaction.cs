using System;
using System.Collections.Generic;
using System.Linq;

namespace LiquidLibrary
{
    public class GenericLiquidReaction()
    {
        internal static ModLog log;

        public Dictionary<Liquid, int> products;

        /// <summary>
        /// The ID of the reaction, used for debugging purposes.
        /// </summary>
        public readonly string reaction_id;

        public int max_reaction_multiplier = 1000;

        public bool use_temperature = false;
        public double min_temperature = -10;
        public double max_temperature = 300;

        /// <summary>
        /// The temperature gained when a reaction occurs.
        /// Positive values are exothermic (increase temperature) and negative values are endothermic.
        /// Temperature difference is calculated by (reaction multiplier * exothermality) / post-reaction volume.
        /// </summary>
        public int exothermality = 0;

        public bool overflows = false;

        /// <summary>
        /// Called before processing a reaction. Returns true if to proceed with the reaction and false to cancel it.
        /// Refer to OnProcessReaction for the parameters provided.
        /// </summary>
        public Func<GameItem, int, int, Dictionary<Liquid, int>, bool> OnProcessReactionEarly;


        // Ugly, but its the easiest way I found to add reference parameters to the variable type
        public delegate int ProcessReaction(GameItem container, int capacity, ref int total_contents, ref Dictionary<Liquid, int> container_contents);

        /// <summary>
        /// <para>
        /// Called when processing a reaction.
        /// All modifications to liquid counts should happen to the references provided to increase performance and for accurate data for following reactions.
        /// </para>
        /// 
        /// WARNING: the default value of OnProcessReaction handles normal operation.
        /// Only replace if you would like to manually handle ALL functionality including OnProcessReactionEarly and OnProcessReactionLate
        /// </summary>
        /// 
        /// <param name="container"> The container in which the reaction is taking place </param>
        /// <param name="capacity"> The capacity of the container </param>
        /// <param name="total_contents"> A reference to the total liquid contents of the contianer </param>
        /// <param name="container_contents"> A reference to a list of the contents of the container </param>
        /// <returns> 1 if any changes were made that require the container's sprite to be updated, otherwise 0 </returns>
        public ProcessReaction OnProcessReaction;

        /// <summary>
        /// Called after the main processing of the reaction. Returns 1 if a change was made that requires the container's sprite to change, otherwise 0.
        /// Refer to OnProcessReaction for the parameters provided.
        /// </summary>
        public ProcessReaction OnProcessReactionLate;

        public Dictionary<Liquid, int> reactants;

        private static int GetMaxReactionsCapacity(int net_liquid, int capacity, int total_contents, int max_reactions)
        {
            if (net_liquid <= 0) return max_reactions;

            // Find maximum reaction count based on remaining capacity (if more product is made than reactants used)
            int remaining_capacity = capacity - total_contents;
            if (remaining_capacity < net_liquid)
            {
                return 0;
            }

            return Math.Min(remaining_capacity / net_liquid, max_reactions);
        }

        // Rather than modifying actual tags in every reaction, speed up performance slightly by only updating a dictionary, then updating tags afterwards
        public int WrappedDefaultReaction(GameItem container, int capacity, ref int total_contents, ref Dictionary<Liquid, int> container_contents)
        {
            double container_temp = container.GetTagReadonly("CONTAINER_TEMP_TAG").GetDouble();

            if (use_temperature && !(container_temp <= max_temperature && container_temp >= min_temperature))
            {
                return 0;
            }

            int max_reactions = max_reaction_multiplier;

            // Uses sum which is O(n), in the future this could be cached and only updated when products or reactants are updated
            int product_per_reaction = products.Values.Sum();
            int reactant_per_reaction = reactants.Values.Sum();

            // Amount of liquid gained per reaction
            int net_liquid = product_per_reaction - reactant_per_reaction;

            if (!overflows){
                // Limit reaction count by container capacity
                max_reactions = GetMaxReactionsCapacity(net_liquid, capacity, total_contents, max_reactions);
            }

            // Limit reaction count by container reactant contents
            foreach (Liquid liquid in reactants.Keys)
            {
                int reaction_quantity = reactants[liquid];
                max_reactions = Math.Min(container_contents[liquid] / reaction_quantity, max_reactions);

                if (max_reactions <= 0)
                {
                    return 0;
                }
            }

            int product_made = max_reactions * product_per_reaction;

            // Remove reactants
            foreach (Liquid liquid in reactants.Keys)
            {
                int reactant_consumed = reactants[liquid] * max_reactions;
                container_contents[liquid] -= reactant_consumed;
            }
            total_contents -= reactant_per_reaction * max_reactions;

            // Prevents the container from being filled over its capacity if overflows is true
            int product_after_overflow = Math.Min(product_made, capacity - total_contents);
            double retained = product_made / product_after_overflow;
            double fraction = 0;

            // Add the created product
            foreach (Liquid liquid in products.Keys){
                int product_created = products[liquid] * max_reactions;
                double actual_product = product_created * retained;

                int rounded_product = (int)Math.Round(actual_product + fraction);
                fraction += actual_product - rounded_product;

                container_contents[liquid] += rounded_product;
            }
            total_contents += product_after_overflow;
            

            if (total_contents > 0 && exothermality != 0){
                // For some reason I can't seem cast the ref to a normal int inline, so just create a new variable for it
                int total_contents_copy = total_contents;

                // Also assigns temp tag for every reaction, may add temperature as a ref as well in the future
                container.ModifyTag("CONTAINER_TEMP_TAG", (tag) => tag.SetDouble(container_temp + exothermality * max_reactions / total_contents_copy));
            }

            return 1;
        }
        public int DefaultReactionFunction(GameItem container, int capacity, ref int total_contents, ref Dictionary<Liquid, int> container_contents)
        {
            int must_update = 0;

            // unholy notation
            // Also, if OnProcessReactionEarly is assigned total_contents and container_contents being refs might cause errors?
            if (!(OnProcessReactionEarly?.Invoke(container, capacity, total_contents, container_contents) ?? true))
            {
                return 0;
            }

            must_update += WrappedDefaultReaction(container, capacity, ref total_contents, ref container_contents);
            must_update += OnProcessReactionLate?.Invoke(container, capacity, ref total_contents, ref container_contents) ?? 0;

            return must_update;
        }

        public void SetReactionTemperatureSettings(double minimum_temperature = -10, double maximum_temperature = 300, int reaction_exothermality = 0)
        {
            min_temperature = minimum_temperature;
            max_temperature = maximum_temperature;
            exothermality = reaction_exothermality;
            use_temperature = true;
        }

        public GenericLiquidReaction(string reaction_identifier, Dictionary<Liquid, int> product_list, Dictionary<Liquid, int> reactant_list) : this()
        {
            reaction_id = reaction_identifier;

            OnProcessReaction = DefaultReactionFunction;

            reactants = reactant_list;
            products = product_list;
        }
    }
}