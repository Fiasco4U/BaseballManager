using System.Collections.Generic;

public class NameData
{
    static List<string> families = new List<string>();
    static List<string> givens = new List<string>();

    public static void Clear()
    {
        families.Clear();
        givens.Clear();
    }

    public static void ADD(string[] fields)
    {
        if (int.Parse(fields[1]) == 1)
        {
            families.Add(fields[2]);
        }
        else
        {
            givens.Add(fields[2]);
        }
    }

    public static string GetName(SeedRandom random)
    {
        return string.Format("{0}{1}", families[random.GetInt(families.Count)], givens[random.GetInt(givens.Count)]);
    }
}
