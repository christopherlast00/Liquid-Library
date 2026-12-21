using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LiquidLibrary.ReactionTypes
{
    public class DegradationReaction : GenericLiquidReaction
    {
        public Liquid liquid;
        public Liquid product;

        public bool use_temperature = false;
        public double min_temperature = -10;
        public double max_temperature = 300;
        public double full_remove_temp = 1000;

        public double removed_percentage;
        public int minimum_amount = -1;

        public double product_percentage;

        public void SetReactionTemperatureSettings(double minimum_temperature = -10, double maximum_temperature = 300, double full_remove_temperature = 1000)
        {
            min_temperature = minimum_temperature;
            max_temperature = maximum_temperature;
            full_remove_temp = full_remove_temperature;
            use_temperature = true;
        }


        public int DefaultReaction(GameItem container, int capacity, ref int total_contents, ref Dictionary<Liquid, int> container_contents,
            Dictionary<Liquid, int> initial_contents, ref double container_temp)
        {
            if (use_temperature && (container_temp < min_temperature || container_temp > max_temperature)) return 0;

            int contents = GetLiquidContent(container_contents, initial_contents, liquid);
            if (contents <= 0) return 0;

            int removed_amount = (int) (removed_percentage * contents);
            if (contents <= minimum_amount || (use_temperature && container_temp >= full_remove_temp)) removed_amount = contents;

            total_contents -= removed_amount;
            ChangeLiquidContent(ref container_contents, initial_contents, liquid, -removed_amount);

            int product_amount = (int) (product_percentage * removed_amount);
            total_contents += product_amount;
            ChangeLiquidContent(ref container_contents, initial_contents, product, product_amount);
            
            return 1;
        }

        public DegradationReaction(string reaction_identifier, Liquid dissipated_liquid, double removed_liquid, Liquid product_liquid, double product_yield, int full_remove_threshold = -1) : base(reaction_identifier)
        {
            OnProcessReaction = DefaultReaction;

            liquid = dissipated_liquid;
            product = product_liquid;

            removed_percentage = removed_liquid;
            product_percentage = product_yield;
            minimum_amount = full_remove_threshold;
        }
    }
}