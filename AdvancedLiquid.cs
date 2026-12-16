using System.Collections.Generic;
using JetBrains.Annotations;

namespace LiquidLibrary
{
    public class AdvancedLiquid()
    {
        private static readonly List<AdvancedLiquid> advanced_liquids = [];
        private static readonly Dictionary<Liquid, AdvancedLiquid> advanced_liquid_dict = [];
        private static readonly Dictionary<string, object> custom_parameter_defaults = [];
        private readonly HashSet<string> tags = [];

        internal static ModLog log;

        public Liquid liquid;

        public bool is_contaminant = false;
        public double price = 0;

        public double[] purity_array = [0.999, 0.99, 0.98, 0.96, 0.9, 0.35, -1];
        public string[] purity_titles = ["Pure Water", "High Quality", "Basewater", "Ghostwater", "Rustwater", "Gutterflow", "Unknown Water"];
        public bool has_custom_purities = false;

        public Dictionary<string, object> custom_parameters = [];

        public AdvancedLiquid(Liquid liquid_object, bool is_liquid_contaminant = false, double price_per_ml = 0) : this()
        {
            liquid = liquid_object;
            is_contaminant = is_liquid_contaminant;
            price = price_per_ml;
        }

        /// <summary>
        ///  Create a liquid and a corresponding advanced liquid
        /// </summary>
        public AdvancedLiquid(string identifier, string displayName, string color, int particleSize = 5, double euphoria = 0,
        double lethality = 0, int purifierRemoveAmount = 4000, bool canBeRemovedByPurifier = true, int filterDurabilityUsage = 2, int boilingPoint = 0, bool evaporates = false)
            : this(ModLiquidLibrary.GenerateLiquid(identifier, displayName, color, particleSize, euphoria, lethality,
                purifierRemoveAmount, canBeRemovedByPurifier, filterDurabilityUsage, boilingPoint, evaporates))
        {}

        /// <summary>
        /// Registers a new custom parameter with a default value that will be used if there is no registered separate value when the parameter is accessed.
        /// WARNING: Attempting to register a custom parameter that has already been registered (by your own mod or another) will cause and error or warning depending on the object type.
        /// </summary>
        public static void RegisterCustomParameter(string key, object default_value)
        {
            if (custom_parameter_defaults.ContainsKey(key))
            {
                if (custom_parameter_defaults[key].GetType() != default_value.GetType()) {
                    log.Error(string.Format("Attempted to register custom parameter \"{0}\" with default \"{1}\" when it was already defined as \"{2}\". This is most likely because multiple mods used the same names for their custom parameters.",
                        key, default_value, custom_parameter_defaults[key]));
                    
                    return;
                } else
                {
                    log.Warning(string.Format("Registered custom parameter \"{0}\" with default value \"{1}\" when it was already defined as \"{2}\" of the same type. This will not cause an error, but may cause unintended effects for some mods.",
                        key, default_value, custom_parameter_defaults[key]));
                }
            }

            custom_parameter_defaults[key] = default_value;
        }

        /// <summary>
        /// Removes an already registered custom parameter
        /// </summary>
        public static void RemoveCustomParameter(string key)
        {
            // vscode says this doesn't need to be guarded by ContainsKey so hope it doesn't explode
            custom_parameter_defaults.Remove(key);
        }

        public static void RegsiterAdvancedLiquid(AdvancedLiquid liquid)
        {
            if (advanced_liquid_dict.ContainsKey(liquid.liquid))
            {
                log.Error(string.Format("Attempted to register an advanced liquid with identifier \"{0}\" after the same liquid has already been registered in another advanced liquid.",
                    liquid.liquid.identifier));
                
                return;
            }

            advanced_liquids.Add(liquid);
            advanced_liquid_dict[liquid.liquid] = liquid;
        }

        public static void RemoveAdvancedLiquid(AdvancedLiquid liquid)
        {
            advanced_liquid_dict.Remove(liquid.liquid);
            advanced_liquids.Remove(liquid);
        }

        public static bool HasAdvanced(Liquid liquid)
        {
            return advanced_liquid_dict.ContainsKey(liquid);
        }

        #nullable enable
        // These functions may be annoying to work with, being nullable, but they won't throw errors
        public static AdvancedLiquid? GetAdvancedLiquidNullable(Liquid liquid)
        {
            return advanced_liquid_dict.TryGetValue(liquid, out AdvancedLiquid? value) ? value : null;
        }

        public static AdvancedLiquid? GetAdvancedLiquidNullable(string liquid_id)
        {
            Liquid? liquid = ModLiquidLibrary.GetLiquidFromIdNullable(liquid_id);
            return liquid == null ? null : GetAdvancedLiquidNullable(liquid);
        }
        #nullable disable

        public static AdvancedLiquid GetAdvancedLiquid(Liquid liquid)
        {
            if (!HasAdvanced(liquid))
            {
                log.Error(string.Format("Attempted to get advanced liquid from liquid with identifier \"{0}\" which does not have a corresponding advanced liquid.",
                    liquid.identifier));
                return null;
            }

            return advanced_liquid_dict[liquid];
        }

        public static AdvancedLiquid GetAdvancedLiquid(string liquid_id)
        {
            if (!ModLiquidLibrary.LiquidExists(liquid_id))
            {
                log.Error(string.Format("Attempted to get advanced liquid from liquid identifier \"{0}\" which does not have a liquid.",
                    liquid_id));
                return null;
            }
            
            Liquid liquid = Liquid.GetLiquidFromId(liquid_id);
            return GetAdvancedLiquid(liquid);
        }

        public bool AddTag(string tag)
        {
            return tags.Add(tag);
        }

        public bool RemoveTag(string tag)
        {
            return tags.Remove(tag);
        }

        public bool IsTag(string tag)
        {
            return tags.Contains(tag);
        }

        public object GetCustomParameter(string key)
        {
            if (custom_parameters.TryGetValue(key, out object param))
            {
                return param;
            }

            if (custom_parameter_defaults.TryGetValue(key, out object param1))
            {
                return param1;
            }

            return null;
        }

        public void SetCustomParameter(string key, object value)
        {
            custom_parameters[key] = value;
        }

        /// <returns>A list of the advanced liquids in the container</returns>
        public List<AdvancedLiquid> GetAdvancedLiquidsInContainer(GameItem container)
        {
            List<AdvancedLiquid> list = [];
            foreach (AdvancedLiquid liquid in advanced_liquids)
            {
                if (container.ReadTagInt(liquid.liquid.currentPart) > 0)
                {
                    list.Add(liquid);
                }
            }

            return list;
        }

        /// <summary>
        /// Determines if a container has a liquid with a specific tag. Do not use this function if you need to check for multiple tags,
        /// use ContainsAdvancedLiquidTags or your own loop for better performance.
        /// </summary>
        /// <returns>true if an advanced liquid in the container is tagged with tag, otherwise false</returns>
        public static bool ContainsAdvancedLiquidTag(GameItem container, string tag)
        {
            foreach (AdvancedLiquid liquid in advanced_liquids)
            {
                if (!liquid.IsTag(tag)) continue;
                if (ContainsAdvancedLiquid(container, liquid)) return true;
            }

            return false;
        }

        /// <summary>
        /// Similar to ContainsAdvancedLiquid but checks all the tags listed. More efficient than calling ContainsAdvancedLiquidTag multiple times.
        /// </summary>
        /// <returns>A hashset containing all the listed tags in the provided list that were also applied to one of the advanced liquids in the container</returns>
        public static HashSet<string> ContainsAdvancedLiquidTags(GameItem container, List<string> tags)
        {
            // Keep track of the tags found already
            HashSet<string> tag_set = [];

            foreach (AdvancedLiquid liquid in advanced_liquids)
            {
                // Skip remaining liquids if all tags have been found already
                if (tags.Count == 0) return tag_set;

                // Don't use a foreach loop since items can be removed while the loop is running
                for (int i = 0; i < tags.Count; i++)
                {
                    string tag = tags[i];

                    if (!liquid.IsTag(tag)) continue;
                    if (container.ReadTagInt(liquid.liquid.currentPart) > 0)
                    {
                        // Remove the tag from the list so it isn't checked for following advanced liquids
                        // This could be slower if just one or a few advanced liquids have all the tags, but its unlikely
                        // This is also O(n) so the function is O(n^2) for tag count, but it shouldn't be a frame eater
                        tags.RemoveAt(i);

                        // Offset the index so it doesn't skip elements
                        i--;

                        tag_set.Add(tag);
                    }
                }
            }

            return tag_set;
        }

        /// <returns>True if the container has the given liquid in it</returns>
        public static bool ContainsAdvancedLiquid(GameItem container, AdvancedLiquid liquid)
        {
            return container.ReadTagInt(liquid.liquid.currentPart) > 0;
        }

        /// <summary>
        /// Gets the purity index given the purity using the purity array of the liquid
        /// </summary>
        public int GetPurityIndex(double purity)
        {
            for (int i = 0; i < purity_array.Length; i++)
            {
                double min_purity = purity_array[i];
                if (purity >= min_purity)
                {
                    return i;
                }
            }
            return 0;
        }

        /// <summary>
        /// Get the purity title from the purity titles of the liquid using the purity index (See GetPurityIndex)
        /// </summary>
        public string GetPurityTitle(int index)
        {
            if (purity_titles.Length > index)
            {
                return purity_titles[index];
            }
            return "";
        }


        /// <summary>
        /// Get the purity title from the purity titles of the liquid using its purity array and the provided purity
        /// </summary>
        public string GetPurityTitle(double purity)
        {
            return GetPurityTitle(GetPurityIndex(purity));
        }
    }
}