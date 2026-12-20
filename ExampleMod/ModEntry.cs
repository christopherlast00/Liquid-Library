using System;
using UnityEngine;
using System.Collections.Generic;

// Make sure you add this to your imports otherwise you can't see the classes implemented by the library
using LiquidLibrary;
using LiquidLibrary.ReactionTypes;

namespace ExampleMod
{
    public class ModEntry : IMod
    {
        // Add your mod id to the beginning of identifiers to prevent conflictions between your mod and other mods that use the library
        public static readonly string modID = "example_mod";
        public static readonly string modIDUpper = modID.ToUpper();

        private static readonly List<Liquid> mod_liquids = [];
        private static readonly List<AdvancedLiquid> mod_advanced_liquids = [];
        private static readonly List<GenericLiquidReaction> mod_reactions = [];

        internal static ModLog log;

        public void Init(ModManifest manifest)
        {
            log = new ModLog(manifest);
        }

        public void OnEnable()
        {
            // Almost all registration of liquids and reactions should happen in here.

            // Register your normal liquids first so you can use them in reactions and advanced liquids
            Liquid foaming_agent = ModLiquidLibrary.GenerateLiquid(ModTags.foaming_agent_identifier, "Foaming Agent", "dddddd");
            Liquid foam = ModLiquidLibrary.GenerateLiquid(ModTags.foam_identifier, "Foam", "aaaaaa");

            Liquid iron_oxide = ModLiquidLibrary.GenerateLiquid(ModTags.iron_oxide_identifier, "Iron Oxide", "a04a10");
            Liquid iron = ModLiquidLibrary.GenerateLiquid(ModTags.iron_identifier, "Iron", "808080");

            Liquid aluminum_oxide = ModLiquidLibrary.GenerateLiquid(ModTags.aluminum_oxide_identifier, "Aluminum Oxide", "dddddd");
            Liquid aluminum = ModLiquidLibrary.GenerateLiquid(ModTags.aluminum_identifier, "Aluminum", "808080");

            mod_liquids.Add(foaming_agent);
            mod_liquids.Add(foam);
            mod_liquids.Add(iron_oxide);
            mod_liquids.Add(iron);
            mod_liquids.Add(aluminum_oxide);
            mod_liquids.Add(aluminum);

            ModLiquidLibrary.RegisterLiquids([..mod_liquids]);

            // After registering normal liquids, if you need to add custom parameters for advanced liquids, do it before creating new advanced liquids
            // Adding advanced liquids before custom parameters doesn't cause issues, but it's good to set custom parameters as you create advanced liquids
            // When default values for custom parameters don't make sense, use an impossible or unreasonable value and detect that where you use it
            // Since oxidation state is generally used for metal cations, it will always be positive, so -1 is an unreasonable value
            AdvancedLiquid.RegisterCustomParameter(ModTags.oxidation_state_property, -1);

            // After registering normal liquids and custom parameters, you can add advanced liquids and reactions in any order
            AdvancedLiquid advanced_iron_oxide = new(iron_oxide);
            // Selling and pricing has not yet been implemented, but it will be in the future
            advanced_iron_oxide.AddTag(ModTags.metal_sell_tag);
            advanced_iron_oxide.SetCustomParameter(ModTags.oxidation_state_property, 3);
            mod_advanced_liquids.Add(advanced_iron_oxide);

            AdvancedLiquid advanced_iron = new(iron);
            advanced_iron.AddTag(ModTags.metal_sell_tag);
            advanced_iron.SetCustomParameter(ModTags.oxidation_state_property, 3);
            mod_advanced_liquids.Add(advanced_iron);

            AdvancedLiquid advanced_aluminum_oxide = new(aluminum_oxide);
            advanced_aluminum_oxide.AddTag(ModTags.metal_sell_tag);
            advanced_aluminum_oxide.SetCustomParameter(ModTags.oxidation_state_property, 3);
            mod_advanced_liquids.Add(advanced_aluminum_oxide);

            AdvancedLiquid advanced_aluminum = new(aluminum);
            advanced_aluminum.AddTag(ModTags.metal_sell_tag);
            advanced_aluminum.SetCustomParameter(ModTags.oxidation_state_property, 3);
            mod_advanced_liquids.Add(advanced_aluminum);

            foreach (AdvancedLiquid advanced_liquid in mod_advanced_liquids)
            {
                AdvancedLiquid.RegsiterAdvancedLiquid(advanced_liquid);
            }

            // Create your reactions and set their settings beforehand
            BasicReaction foam_reaction = new(ModTags.foam_reaction_identifier,
                // Define the products created first
                new()
                {
                    // Creates 1 L of foam per 1 mL of foaming agent
                    {foam, 1000}
                },
                // Define the reactants used second
                new()
                {
                   {foaming_agent, 1},
                   {Liquid.GetLiquidFromId("water"), 4}
                }
            )
            {
                // Allows foam to overflow when theres too much liquid reacting
                overflows = true,
                // Slow the reaction down
                max_reaction_multiplier = 200
            };
            mod_reactions.Add(foam_reaction);

            BasicReaction thermite_reaction = new(ModTags.thermite_reaction_identifier,
                new()
                {
                   {aluminum_oxide, 1},
                   {iron, 1}
                },

                new()
                {
                    {iron_oxide, 1},
                    {aluminum, 1}
                }
            )
            {
                // Set the reaction to release a lot of heat
                // This setting will add 100 degrees to the mixture if all of it reacted and it is pure
                exothermality = 100,
                // Set the reaction to only occur while the mixture is already hot. You can also use SetReactionTemperatureSettings to do this afterwards
                use_temperature = true,
                min_temperature = 100,
                max_temperature = 1000,
                // Speed the reaction up to process 100mL per second
                max_reaction_multiplier = 100000
            };
            mod_reactions.Add(thermite_reaction);

            // Finally, you register the reactions that should be handled automatically.
            // Liquid reactions don't have to be registered at all to be used,
            // you just have to handle them yourself if they aren't registered in the LiquidReactionHandler
            LiquidReactionHandler.RegisterReactions([..mod_reactions]);

            ModHelper.AddDebugPanel(modID, modID+"_tools", "Example Mod", ["Custom Liquids"]);

            // Add some debug buttons for testing
            ModHelper.AddDebugFunction(modID, "Custom Liquids", "1mL Foaming Agent", delegate
            {
                GameItem dropper = DirectoryMaster.Item("1ml_dropper");
                WaterHelper.AddMaxLiquid(dropper, ModTags.foaming_agent_identifier);
                GraphUtils.EmporiumTryAdd(dropper);
            });

            ModHelper.AddDebugFunction(modID, "Custom Liquids", "5mL Foaming Agent", delegate
            {
                GameItem dropper = DirectoryMaster.Item("5ml_dropper");
                WaterHelper.AddMaxLiquid(dropper, ModTags.foaming_agent_identifier);
                GraphUtils.EmporiumTryAdd(dropper);
            });

            ModHelper.AddDebugFunction(modID, "Custom Liquids", "Iron Oxide", delegate
            {
                GameItem bottle = DirectoryMaster.Item("mini_bottle");
                WaterHelper.AddMaxLiquid(bottle, ModTags.iron_oxide_identifier);
                GraphUtils.EmporiumTryAdd(bottle);
            });

            ModHelper.AddDebugFunction(modID, "Custom Liquids", "Iron", delegate
            {
                GameItem bottle = DirectoryMaster.Item("mini_bottle");
                WaterHelper.AddMaxLiquid(bottle, ModTags.iron_identifier);
                GraphUtils.EmporiumTryAdd(bottle);
            });

            ModHelper.AddDebugFunction(modID, "Custom Liquids", "Aluminum", delegate
            {
                GameItem bottle = DirectoryMaster.Item("mini_bottle");
                WaterHelper.AddMaxLiquid(bottle, ModTags.aluminum_identifier);
                GraphUtils.EmporiumTryAdd(bottle);
            });

            ModHelper.AddDebugFunction(modID, "Custom Liquids", "Aluminum Oxide", delegate
            {
                GameItem bottle = DirectoryMaster.Item("mini_bottle");
                WaterHelper.AddMaxLiquid(bottle, ModTags.aluminum_oxide_identifier);
                GraphUtils.EmporiumTryAdd(bottle);
            });
        }
        public void OnDisable()
        {
            // Make sure that you clean up the liquids and reactions you registered earlier when your mod is disabled
            // Also be sure to clean up in approximately the opposite order you registered things to prevent items that depend on others from being removed after

            ModHelper.RemoveDebugFunctions(modID);

            LiquidReactionHandler.RemoveReactions([..mod_reactions]);

            foreach (AdvancedLiquid advanced_liquid in mod_advanced_liquids)
            {
                AdvancedLiquid.RemoveAdvancedLiquid(advanced_liquid);
            }

            AdvancedLiquid.RemoveCustomParameter(ModTags.oxidation_state_property);

            // By collecting your liquids in a list like I did you can easily remove them all with one function call
            // [..mod_liquids] unpacks the liquids into an array that can be passed as the parameter instead of a list
            // You can also add each liquid as a separate parameter if you so choose
            ModLiquidLibrary.RemoveLiquids([..mod_liquids]);
            mod_liquids.Clear();
        }
    }
}