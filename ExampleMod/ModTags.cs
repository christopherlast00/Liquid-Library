using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using LiquidLibrary;

namespace ExampleMod
{
    // I suggest using a class like this so tags, identifiers, etc. can be compiled together and changed without having to find all instances in the code.
    // It also means that dependent mods don't have to update every time you make a change to a tag's name since they can use your variables.
    public static class ModTags
    {
        public static readonly string foaming_agent_identifier = ModEntry.modIDUpper + "_LIQUID_FOAMING_AGENT";
        public static readonly string foam_identifier = ModEntry.modIDUpper + "_LIQUID_FOAM";
        public static readonly string iron_oxide_identifier = ModEntry.modIDUpper + "_LIQUID_IRON_OXIDE";
        public static readonly string iron_identifier = ModEntry.modIDUpper + "_LIQUID_IRON";
        public static readonly string aluminum_oxide_identifier = ModEntry.modIDUpper + "_LIQUID_ALUMINUM_OXIDE";
        public static readonly string aluminum_identifier = ModEntry.modIDUpper + "_LIQUID_ALUMINUM";

        public static readonly string oxidation_state_property = ModEntry.modIDUpper + "_OXIDATION_STATE";

        public static readonly string metal_sell_tag = ModEntry.modIDUpper + "_LIQUID_METAL";

        public static readonly string foam_reaction_identifier = ModEntry.modIDUpper + "_FOAM_REACTION";
        public static readonly string thermite_reaction_identifier = ModEntry.modIDUpper + "_THERMITE_REACTION";
        
        public static readonly string metal_buyer_identifier = ModEntry.modIDUpper + "_METAL_BUYER";
    }
}