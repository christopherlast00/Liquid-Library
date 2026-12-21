using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LiquidLibrary.ReactionTypes
{
    public class AdvancedDissipationReaction : GenericLiquidReaction
    {
        public Liquid liquid;

        public bool use_temperature = false;
        public double min_temperature = -10;
        public double max_temperature = 300;

        public Dictionary<double, double> dissipation_rates;

        public void SetReactionTemperatureSettings(double minimum_temperature = -10, double maximum_temperature = 300)
        {
            min_temperature = minimum_temperature;
            max_temperature = maximum_temperature;
            use_temperature = true;
        }


        public int DefaultReaction(GameItem container, int capacity, ref int total_contents, ref Dictionary<Liquid, int> container_contents,
            Dictionary<Liquid, int> initial_contents, ref double container_temp)
        {
            if (use_temperature && (container_temp < min_temperature || container_temp > max_temperature)) return 0;

            int contents = GetLiquidContent(container_contents, initial_contents, liquid);
            if (contents <= 0) return 0;

            double removed_percentage = LiquidLibraryUtils.InterpolateDict(dissipation_rates, container_temp);

            int removed_amount = (int) (removed_percentage * contents);

            total_contents -= removed_amount;
            ChangeLiquidContent(ref container_contents, initial_contents, liquid, -removed_amount);
            
            return 1;
        }

        public AdvancedDissipationReaction(string reaction_identifier, Liquid dissipated_liquid, Dictionary<double, double> dissipation_rates) : base(reaction_identifier)
        {
            OnProcessReaction = DefaultReaction;

            liquid = dissipated_liquid;
            this.dissipation_rates = dissipation_rates;
        }
    }
}