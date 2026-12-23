using System;
using System.Collections.Generic;
using System.Data.Common;

namespace LiquidLibrary
{
    public static class ModLiquidLibrary
    {
        // Adding custom liquids cannot be done by postfixing Liquid.InitLiquids.
        // This (I assume) is a result of Liquid.Liquids being assigned immediately, before mods are initialized and their harmony patches take effect.
        // This library is just a few basic functions to make it easier to register and remove custom liquids as well as adding a few small convenience functions.

        internal static ModLog log;

        public const int liquid_check_categories = 5;
        private static readonly List<List<Liquid>> liquid_check_order = new(liquid_check_categories);
        private static readonly Dictionary<Liquid, int> check_categories = new()
        {
            // Extremely common liquids
            {Liquid.GetLiquidFromId("water"), 0},
            {Liquid.GetLiquidFromId("heavy_metal"), 0},
            {Liquid.GetLiquidFromId("chemical_contaminant"), 0},

            // Common contaminants and ingredients
            {Liquid.GetLiquidFromId("alcohol"), 2},
            {Liquid.GetLiquidFromId("acid"), 2},
            {Liquid.GetLiquidFromId("base"), 2},
            {Liquid.GetLiquidFromId("lipobond_agent"), 2},
            {Liquid.GetLiquidFromId("protein"), 2},
            {Liquid.GetLiquidFromId("fat"), 2},
            {Liquid.GetLiquidFromId("organic_waste"), 2},
            {Liquid.GetLiquidFromId("microbe"), 2},
            {Liquid.GetLiquidFromId("physical_contaminant"), 2},
            {Liquid.GetLiquidFromId("mineral"), 2},
            {Liquid.GetLiquidFromId("black_powder"), 2},
            {Liquid.GetLiquidFromId("saltpeter"), 2},
            {Liquid.GetLiquidFromId("char"), 2},
            {Liquid.GetLiquidFromId("sulfur"), 2},
            {Liquid.GetLiquidFromId("catalytic_culture"), 2},

            // Common liquid drugs and drug ingredients
            {Liquid.GetLiquidFromId("caffeine"), 2},
            {Liquid.GetLiquidFromId("coffee_mush"), 2},
            {Liquid.GetLiquidFromId("dream_cap_extract"), 2},
            {Liquid.GetLiquidFromId("dream_cap_mush"), 2},
            {Liquid.GetLiquidFromId("nightmare_extract"), 2},
            {Liquid.GetLiquidFromId("nightmare_cap_mush"), 2},
            {Liquid.GetLiquidFromId("methylol"), 2},
            {Liquid.GetLiquidFromId("reducing_agent"), 2},
            {Liquid.GetLiquidFromId("fanta"), 2},
            {Liquid.GetLiquidFromId("stabilizing_agent"), 2},
            {Liquid.GetLiquidFromId("nomore"), 2},

            // Rarer drugs and easily removed/uncommon contaminants
            {Liquid.GetLiquidFromId("debris"), 2},
            {Liquid.GetLiquidFromId("starch"), 2},
            {Liquid.GetLiquidFromId("sugar"), 2},
            {Liquid.GetLiquidFromId("plant_matter"), 2},
            {Liquid.GetLiquidFromId("contraceptive"), 2},
            {Liquid.GetLiquidFromId("zyanide"), 2},

            // Extremely short lived
            {Liquid.GetLiquidFromId("chlorine"), 4},

            // I don't think these are usually stored in bottles
            {Liquid.GetLiquidFromId("livestock_steroid"), 4},
            {Liquid.GetLiquidFromId("livestock_immunity"), 4},
            {Liquid.GetLiquidFromId("wine_extract"), 4},

            // Completely unused so far
            {Liquid.GetLiquidFromId("microplastic"), 4},
        };

        internal static void Init()
        {
            for (int i = 0; i < liquid_check_categories; i++)
            {
                liquid_check_order.Add([]);
            }

            foreach(Liquid liquid in check_categories.Keys)
            {
                liquid_check_order[check_categories[liquid]].Add(liquid);
            }
        }

        /// <summary>
        /// Generates a liquid with the provided properties. Default properties are designed for a drug
        /// </summary>
        public static Liquid GenerateLiquid(string identifier, string displayName, string color, int particleSize = 5, double euphoria = 0, double lethality = 0,
            int purifierRemoveAmount = 4000, bool canBeRemovedByPurifier = true, int filterDurabilityUsage = 2, int boilingPoint = 0, bool evaporates = false)
        {
            Liquid liquid = new()
            {
                displayName = displayName,
                identifier = identifier,
                part = "PART_" + identifier.ToUpperInvariant(),
                currentPart = "CURRENT_PART_" + identifier.ToUpperInvariant(),
                particleSize = particleSize,
                color = color,
                euphoria = euphoria,
                lethality = lethality,
                basePurifierRemoveAmount = purifierRemoveAmount,
                canBeRemovedByPurifier = canBeRemovedByPurifier,
                filterDurabilityUsage = filterDurabilityUsage,
                boilingPoint = boilingPoint,
                isEvaporative = evaporates
            };

            return liquid;
        }


        public static bool LiquidExists(string liquid_id)
        {
            return Liquid.LiquidDict.ContainsKey(liquid_id);
        }


        #nullable enable
        /// <summary>
        /// Returns the liquid registered with the provided identifier. Does not throw an error if the liquid does not exist.
        /// </summary>
        public static Liquid? GetLiquidFromIdNullable(string liquid_id)
        {
            Liquid.LiquidDict.TryGetValue(liquid_id, out var liquid);
            return liquid;
        }
        #nullable disable


        public static void RegisterLiquid(Liquid liquid, int check_priority = 3)
        {
            if (check_priority < 0 || check_priority >= liquid_check_categories) check_priority = 3;

            if (IsRegistered(liquid.identifier))
            {
                log.Error(string.Format("Attempted to register a liquid with identifier {0} when a liquid with the same identifier was already registered",
                    liquid.identifier));
                return;
            }

            Liquid.Liquids.Add(liquid);
            Liquid.LiquidDict[liquid.identifier] = liquid;

            liquid_check_order[check_priority].Add(liquid);
            check_categories.Add(liquid, check_priority);
        }

        public static void RegisterLiquids(Liquid[] liquids, int check_priority = 3)
        {
            foreach (Liquid liquid in liquids)
            {
                RegisterLiquid(liquid, check_priority);
            }
        }

        public static bool IsRegistered(string identifier)
        {
            return Liquid.LiquidDict.ContainsKey(identifier);
        }


        public static void RemoveLiquid(string identifier)
        {
            if (!Liquid.LiquidDict.TryGetValue(identifier, out var liquid)) return;
            RemoveLiquid(liquid);
        }

        public static void RemoveLiquid(Liquid liquid)
        {
            Liquid.LiquidDict.Remove(liquid.identifier);
            // O(n) time complexity, there may be a way to optimize this more
            Liquid.Liquids.Remove(liquid);

            if (!check_categories.TryGetValue(liquid, out int category)) return;
            check_categories.Remove(liquid);
            liquid_check_order[category].Remove(liquid);
        }

        public static void RemoveLiquids(string[] identifiers)
        {
            foreach(string identifier in identifiers) RemoveLiquid(identifier);
        }

        public static void RemoveLiquids(Liquid[] liquids)
        {
            foreach(Liquid liquid in liquids) RemoveLiquid(liquid);
        }


        public static int GetLiquidContent(GameItem container, Liquid liquid)
        {
            return container.ReadTagInt(liquid.currentPart);
        }

        public static (Dictionary<string, int>, int) GetLiquidPartsInfoStr(GameItem container)
        {
            Dictionary<string, int> parts = [];
            int total_parts = 0;
            foreach (Liquid liquid in Liquid.Liquids)
            {
                parts[liquid.identifier] = GetLiquidContent(container, liquid);
                total_parts += parts[liquid.identifier];
            }

            return (parts, total_parts);
        }

        public static (Dictionary<Liquid, int>, int) GetLiquidPartsInfo(GameItem container)
        {
            Dictionary<Liquid, int> parts = [];
            int total_parts = 0;
            foreach (Liquid liquid in Liquid.Liquids)
            {
                parts[liquid] = GetLiquidContent(container, liquid);
                total_parts += parts[liquid];
            }

            return (parts, total_parts);
        }

        public static Dictionary<string, int> GetLiquidPartsDictStr(GameItem container)
        {
            Dictionary<string, int> parts = [];
            foreach (Liquid liquid in Liquid.Liquids)
            {
                parts[liquid.identifier] = GetLiquidContent(container, liquid);
            }

            return parts;
        }

        public static Dictionary<Liquid, int> GetLiquidPartsDict(GameItem container)
        {
            Dictionary<Liquid, int> parts = [];
            foreach (Liquid liquid in Liquid.Liquids)
            {
                parts[liquid] = GetLiquidContent(container, liquid);
            }

            return parts;
        }
        

        public static bool IsEmpty(GameItem container)
        {
            foreach(List<Liquid> category in liquid_check_order)
            {
                foreach(Liquid liquid in category)
                {
                    if (GetLiquidContent(container, liquid) > 0) return false;
                }
            }

            return true;
        }

        /// <summary>
        /// Sets the contents of a container to a provided content list.
        /// Only sets liquids that are registered to Liquid.Liquids and removes all liquids not listed in contents.
        /// </summary>
        public static void SetContainerContents(GameItem container, Dictionary<Liquid, int> contents, bool skip_validate_tags = false)
        {
            foreach (Liquid liquid in Liquid.Liquids)
            {
                if (!container.state.TryGetTag(liquid.currentPart, out TagState tag))
                {
                    tag = new TagState(TagSystem.StringToDisplayString(liquid.currentPart));
                    container.state.dict.Add(liquid.currentPart, tag);
                }

                tag.valueInt = contents.TryGetValue(liquid, out int value) ? value : 0;
            }
        }

        /// <summary>
        /// Sets the contents of a container to a provided content list.
        /// Does not remove unlisted liquids, but is usually more efficient than SetContainerContents.
        /// </summary>
        public static void SetContainerContentsNoRemove(GameItem container, Dictionary<Liquid, int> contents)
        {
            foreach (Liquid liquid in contents.Keys)
            {
                if (!container.state.TryGetTag(liquid.currentPart, out TagState tag))
                {
                    tag = new TagState(TagSystem.StringToDisplayString(liquid.currentPart));
                    container.state.dict.Add(liquid.currentPart, tag);
                }

                tag.valueInt = contents[liquid];
            }
        }


        /// <summary>
        /// Formats a liquid count into a string to be displayed based on its size.
        /// Rounds decimals to the nearest thousandth and only displays count in uL, mL, or L.
        /// </summary>
        public static string FormatLiquid(int count)
        {
            // double count_log = Math.Log10(count) / 3;
            // int flog = (int) Math.Floor(count_log);
            // int divisor = (int) Math.Pow(1000, flog);

            if (count < 1e3)
            {
                return count.ToString() + "uL";
            }

            if (count < 1e6)
            {
                return (count * 1e-3).ToString() + "mL";
            }

            return (Math.Floor(count * 1e-3) * 1e-3).ToString() + "L";
        }
    }
}