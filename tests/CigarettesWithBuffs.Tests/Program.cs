using System;
using System.Collections.Generic;
using CigarettesWithBuffs.Logic;

internal static class Program
{
    private static int _failures;

    private static int Main()
    {
        Test("recipe: reads the default", () =>
        {
            Check(RecipeText.TryParse("Dandelion:2,Resin:1", out List<KeyValuePair<string, int>> r));
            Check(r.Count == 2 && r[0].Key == "Dandelion" && r[0].Value == 2 && r[1].Key == "Resin" && r[1].Value == 1);
        });
        Test("recipe: allows spaces", () => Check(RecipeText.TryParse(" Dandelion : 2 , Resin : 1 ", out _)));
        foreach (string bad in new[] { null, "", "  ", "Dandelion", "Dandelion:0", "Dandelion:-1", "Dandelion:x", ":2", "Dandelion:2,", "Resin:1,Resin:2", "a:1:2" })
        {
            Test("recipe: rejects " + (bad == null ? "null" : "\"" + bad + "\""), () => Check(!RecipeText.TryParse(bad, out _)));
        }
        Test("herb: reads one item", () =>
        {
            Check(RecipeText.TryParseOne("Dandelion:3", out KeyValuePair<string, int> herb));
            Check(herb.Key == "Dandelion" && herb.Value == 3);
        });
        foreach (string bad in new[] { null, "", "Dandelion", "Dandelion:0", "Dandelion:3,Thistle:3" })
        {
            Test("herb: rejects " + (bad == null ? "null" : "\"" + bad + "\""), () => Check(!RecipeText.TryParseOne(bad, out _)));
        }
        Test("burn: a full cig lasts the whole burn time", () =>
        {
            Check(Near(Burn.After(100f, 300f, 150f, 1f), 50f));
            Check(Burn.After(100f, 300f, 299f, 1f) > 0f);
            Check(Burn.After(100f, 300f, 301f, 1f) == 0f);
        });
        Test("burn: small steps add up", () =>
        {
            float left = 100f;
            for (int i = 0; i < 50 * 150; i++) left = Burn.After(left, 300f, 0.02f, 1f);
            Check(Math.Abs(left - 50f) < 0.5f, "left " + left);
        });
        Test("burn: follows the world's durability rate", () => Check(Near(Burn.After(100f, 300f, 150f, 0.5f), 75f)));
        Test("burn: rate 0 never burns", () => Check(Burn.After(40f, 300f, 1000f, 0f) == 40f));
        Test("burn: bad times use the minimum", () =>
        {
            foreach (float bad in new[] { 0f, -5f, float.NaN }) Check(Near(Burn.DrainPerSecond(bad), 10f));
        });

        Test("resistance: percent is taken off a normal hit", () =>
        {
            Check(Near(Resistance.ScaleBeforeGame(50f, 1f), 0.5f));
            Check(Near(Resistance.ScaleBeforeGame(30f, 1f), 0.7f));
            Check(Resistance.ScaleBeforeGame(0f, 1f) == 1f);
            Check(Resistance.ScaleBeforeGame(100f, 1f) == 0f);
        });
        Test("resistance: the strongest one counts", () =>
        {
            // A stronger mead (0.25) wins over 50%. A 90% cig wins over the mead.
            Check(Near(0.25f * Resistance.ScaleBeforeGame(50f, 0.25f), 0.25f));
            Check(Near(0.25f * Resistance.ScaleBeforeGame(90f, 0.25f), 0.1f));
        });
        Test("resistance: still helps when weak", () => Check(Near(1.5f * Resistance.ScaleBeforeGame(50f, 1.5f), 0.75f)));
        Test("resistance: odd values are safe", () =>
        {
            Check(Resistance.ScaleBeforeGame(50f, 0f) == 1f);
            Check(Resistance.ScaleBeforeGame(-20f, 1f) == 1f);
            Check(Resistance.ScaleBeforeGame(900f, 1f) == 0f);
            Check(Resistance.ScaleBeforeGame(float.NaN, 1f) == 1f);
        });

        Console.WriteLine(_failures == 0 ? "All tests passed." : _failures + " test(s) failed.");
        return _failures == 0 ? 0 : 1;
    }

    private static bool Near(float a, float b) => Math.Abs(a - b) < 0.01f;

    private static void Test(string name, Action body)
    {
        try
        {
            body();
            Console.WriteLine("PASS " + name);
        }
        catch (Exception e)
        {
            _failures++;
            Console.WriteLine("FAIL " + name + ": " + e.Message);
        }
    }

    private static void Check(bool condition, string message = "check failed")
    {
        if (!condition) throw new Exception(message);
    }
}
