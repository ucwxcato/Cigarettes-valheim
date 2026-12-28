using System;
using System.Collections.Generic;

namespace CigarettesWithBuffs.Logic
{
    // Parses recipe settings such as "Dandelion:2,Resin:1".
    internal static class RecipeText
    {
        internal static bool TryParse(string text, out List<KeyValuePair<string, int>> ingredients)
        {
            ingredients = new List<KeyValuePair<string, int>>();
            if (string.IsNullOrWhiteSpace(text)) return false;

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (string entry in text.Split(','))
            {
                string[] parts = entry.Split(':');
                if (parts.Length != 2) return false;
                string name = parts[0].Trim();
                if (name.Length == 0 || !seen.Add(name)) return false;
                if (!int.TryParse(parts[1].Trim(), out int amount) || amount <= 0) return false;
                ingredients.Add(new KeyValuePair<string, int>(name, amount));
            }
            return true;
        }

        // For settings that name a single item, such as "Dandelion:3".
        internal static bool TryParseOne(string text, out KeyValuePair<string, int> ingredient)
        {
            bool valid = TryParse(text, out List<KeyValuePair<string, int>> ingredients) && ingredients.Count == 1;
            ingredient = valid ? ingredients[0] : default(KeyValuePair<string, int>);
            return valid;
        }
    }
}
