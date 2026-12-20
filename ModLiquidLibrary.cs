using System;
using System.Collections.Generic;

namespace LiquidLibrary
{
    public static class ModLiquidLibrary
    {
        // Adding custom liquids cannot be done by postfixing Liquid.InitLiquids.
        // This (I assume) is a result of Liquid.Liquids being assigned immediately, before mods are initialized and their harmony patches take effect.
        // This library is just a few basic functions to make it easier to register and remove custom liquids as well as adding a few small convenience functions.

        internal static ModLog log;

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


        public static void RegisterLiquid(Liquid liquid)
        {
            if (IsRegistered(liquid.identifier))
            {
                log.Error(string.Format("Attempted to register a liquid with identifier {0} when a liquid with the same identifier was already registered",
                    liquid.identifier));
                return;
            }

            Liquid.Liquids.Add(liquid);
            Liquid.LiquidDict[liquid.identifier] = liquid;
        }

        public static void RegisterLiquids(params Liquid[] liquids)
        {
            foreach (Liquid liquid in liquids)
            {
                RegisterLiquid(liquid);
            }
        }

        public static bool IsRegistered(string identifier)
        {
            return Liquid.LiquidDict.ContainsKey(identifier);
        }


        public static void RemoveLiquid(string identifier)
        {
            if (!Liquid.LiquidDict.TryGetValue(identifier, out var liquid)) return;
            Liquid.LiquidDict.Remove(identifier);

            // O(n) time complexity, there may be a way to optimize this more
            Liquid.Liquids.Remove(liquid);
        }

        public static void RemoveLiquid(Liquid liquid)
        {
            RemoveLiquid(liquid.identifier);
        }

        public static void RemoveLiquids(string[] identifiers)
        {
            foreach(string identifier in identifiers)
            {
                RemoveLiquid(identifier);
            }
        }

        public static void RemoveLiquids(Liquid[] liquids)
        {
            foreach(Liquid liquid in liquids)
            {
                RemoveLiquid(liquid);
            }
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
        

        /// <summary>
        /// Sets the contents of a container to a provided content list.
        /// Only sets liquids that are registered to Liquid.Liquids and removes all liquids not listed in contents.
        /// </summary>
        public static void SetContainerContents(GameItem container, Dictionary<Liquid, int> contents, bool skip_validate_tags = false)
        {
            foreach (Liquid liquid in Liquid.Liquids)
            {
                container.ModifyTag(liquid.currentPart, (tag) => tag.SetInt(contents.TryGetValue(liquid, out int value) ? value : 0), skip_validate_tags);
            }
        }

        /// <summary>
        /// Sets the contents of a container to a provided content list.
        /// Does not remove unlisted liquids, but is usually more efficient than SetContainerContents.
        /// </summary>
        public static void SetContainerContentsNoRemove(GameItem container, Dictionary<Liquid, int> contents, bool skip_validate_tags = false)
        {
            foreach (Liquid liquid in contents.Keys)
            {
                container.ModifyTag(liquid.currentPart, (tag) => tag.SetInt(contents.TryGetValue(liquid, out int value) ? value : 0), skip_validate_tags);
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