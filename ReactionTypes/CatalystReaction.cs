using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LiquidLibrary.ReactionTypes
{
    public class CatalystReaction : GenericLiquidReaction
    {
        public Liquid liquid;
        public Liquid catalyst;

        public double optimal_ratio;
        public double reaction_percentage;
        public int min_reaction;

        public Liquid liquid_good;
        public Liquid liquid_bad;

        public double max_yield;

        public bool use_temperature = false;
        public double min_temperature = -10;
        public double max_temperature = 300;


        public void SetReactionTemperatureSettings(double minimum_temperature = -10, double maximum_temperature = 300)
        {
            min_temperature = minimum_temperature;
            max_temperature = maximum_temperature;
            use_temperature = true;
        }

        public int DefaultReaction(GameItem container, int capacity, ref int total_contents, ref Dictionary<Liquid, int> container_contents,
            Dictionary<Liquid, int> initial_contents, ref double container_temp)
        {
            if (container_temp < min_temperature || container_temp > max_temperature) return 0;

            int reactant_content = GetLiquidContent(container_contents, initial_contents, liquid);
            int catalyst_content = GetLiquidContent(container_contents, initial_contents, catalyst);

            if (reactant_content <= 0 || catalyst_content <= 0) return 0;

            int to_process = Math.Max((int) Math.Round(reactant_content * reaction_percentage), min_reaction);
            to_process = Math.Min(to_process, reactant_content);

            double catalyst_ratio = catalyst_content / reactant_content;
            double output_purity = catalyst_ratio >= optimal_ratio ? max_yield : max_yield * catalyst_ratio / optimal_ratio;

            ChangeLiquidContent(ref container_contents, initial_contents, liquid, -to_process);

            int extract_amount = (int) (output_purity * to_process);
            ChangeLiquidContent(ref container_contents, initial_contents, liquid_good, extract_amount);
            ChangeLiquidContent(ref container_contents, initial_contents, liquid_bad, to_process - extract_amount);

            return 1;
        }

        public CatalystReaction(string reaction_identifier, Liquid reactant_liquid, Liquid catalyst_liquid, double min_optimal_ratio, double reaction_amount, int min_reaction_size, Liquid result_good, Liquid result_bad, double max_yield) : base(reaction_identifier)
        {
            OnProcessReaction = DefaultReaction;

            liquid = reactant_liquid;
            catalyst = catalyst_liquid;

            optimal_ratio = min_optimal_ratio;
            reaction_percentage = reaction_amount;
            min_reaction = min_reaction_size;

            liquid_good = result_good;
            liquid_bad = result_bad;
            this.max_yield = Math.Clamp(max_yield, 0, 1);
        }
    }
}