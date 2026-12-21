using System;
using System.Collections.Generic;
using System.Linq;

namespace LiquidLibrary.ReactionTypes
{
    public class BasicReaction : GenericLiquidReaction
    {
        public Dictionary<Liquid, int> reactants;
        public Dictionary<Liquid, int> products;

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


        // Rather than modifying actual tags in every reaction, speed up performance slightly by only updating a dictionary, then updating tags after all reactions have been processed
        public int DefaultReaction(GameItem container, int capacity, ref int total_contents, ref Dictionary<Liquid, int> container_contents,
            Dictionary<Liquid, int> initial_contents, ref double container_temp)
        {
            if (use_temperature && !(container_temp <= max_temperature && container_temp >= min_temperature)) return 0;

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
                max_reactions = Math.Min(GetLiquidContent(container_contents, initial_contents, liquid) / reaction_quantity, max_reactions);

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
                ChangeLiquidContent(ref container_contents, initial_contents, liquid, -reactant_consumed);
            }
            total_contents -= reactant_per_reaction * max_reactions;

            // Prevents the container from being filled over its capacity if overflows is true
            int product_after_overflow = Math.Min(product_made, capacity - total_contents);
            double retained = ((double)product_after_overflow) / product_made;
            double fraction = 0;

            // Add the created product
            foreach (Liquid liquid in products.Keys){
                int product_created = products[liquid] * max_reactions;
                double actual_product = product_created * retained + fraction;

                int rounded_product = (int)Math.Round(actual_product);
                fraction += actual_product - rounded_product;

                ChangeLiquidContent(ref container_contents, initial_contents, liquid, rounded_product);
            }
            total_contents += product_after_overflow;


            if (total_contents > 0 && exothermality != 0) container_temp += exothermality * max_reactions / total_contents;

            return 1;
        }
        public void SetReactionTemperatureSettings(double minimum_temperature = -10, double maximum_temperature = 300, int reaction_exothermality = 0)
        {
            min_temperature = minimum_temperature;
            max_temperature = maximum_temperature;
            exothermality = reaction_exothermality;
            use_temperature = true;
        }

        public BasicReaction(string reaction_identifier, Dictionary<Liquid, int> product_list, Dictionary<Liquid, int> reactant_list) : base(reaction_identifier)
        {
            OnProcessReaction = DefaultReaction;

            reactants = reactant_list;
            products = product_list;
        }
    }
}