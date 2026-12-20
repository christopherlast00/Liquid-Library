using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace LiquidLibrary
{
    public class LiquidLibraryUtils
    {
        public static double InterpolateDict(Dictionary<double, double> dict, double x)
        {
            // Don't go through the entire dictionary if it's past the final entry to increase performance
            double last_index = dict.Keys.Last();
            if (x >= last_index) return dict.Values.Last();

            double min_index = dict.Keys.First();
            foreach (double max_index in dict.Keys)
            {
                if (x > max_index) {
                    min_index = max_index;
                    continue;
                }

                // if min and max indices are equal, the value will be as well. If not, interpolate between them
                return min_index == max_index ? max_index :
                    dict[min_index] + (dict[max_index] - dict[min_index]) * (x - min_index) / (max_index - min_index);
            }

            // This should never be reached, but it silences the error that not all code paths return a value
            return min_index;
        }
    }
}