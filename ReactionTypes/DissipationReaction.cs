using System;
using System.Collections.Generic;

namespace LiquidLibrary.ReactionTypes
{
    public class DissipationReaction : GenericLiquidReaction
    {
        public Liquid liquid;

        public bool use_temperature = false;
        public double min_temperature = -10;
        public double max_temperature = 300;
        public double full_remove_temp = 1000;

        public double removed_percentage;
        public int minimum_amount = -1;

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
            if (use_temperature && (container_temp < min_temperature || (use_temperature && container_temp > max_temperature))) return 0;

            int contents = GetLiquidContent(container_contents, initial_contents, liquid);
            if (contents <= 0) return 0;

            int removed_amount = (int) (removed_percentage * contents);
            if (contents <= minimum_amount || container_temp >= full_remove_temp) removed_amount = contents;

            total_contents -= removed_amount;
            ChangeLiquidContent(ref container_contents, initial_contents, liquid, -removed_amount);
            
            return 1;
        }

        public DissipationReaction(string reaction_identifier, Liquid dissipated_liquid, double removed_liquid, int full_remove_threshold = -1) : base(reaction_identifier)
        {
            OnProcessReaction = DefaultReaction;

            liquid = dissipated_liquid;
            removed_percentage = removed_liquid;
            minimum_amount = full_remove_threshold;
        }
    }
}