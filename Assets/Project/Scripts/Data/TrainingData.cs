using System.Collections.Generic;
using System.Globalization;

public class TrainingData
{
    class CSV
    {
        public readonly int key;
        public readonly string name;
        public readonly string desc;
        public readonly List<StatType> stats = new List<StatType>();
        public readonly float chance;
        public readonly int condition;
        public readonly string icon;

        public CSV(string[] fields)
        {
            int column = 0;

            key = int.Parse(fields[column++]);
            name = fields[column++];
            desc = fields[column++];

            for (int i = 0; i < 3; i++)
            {
                int stat = int.Parse(fields[column++]);

                if (stat >= 0)
                {
                    stats.Add((StatType)stat);
                }
            }

            chance = float.Parse(fields[column++], CultureInfo.InvariantCulture);
            condition = int.Parse(fields[column++]);
            icon = fields[column++];
        }
    }

    static Dictionary<int, CSV> csv = new Dictionary<int, CSV>();

    public static void Clear()
    {
        csv.Clear();
    }

    public static void ADD(string[] fields)
    {
        csv.Add(int.Parse(fields[0]), new CSV(fields));
    }

    public static List<int> GetKeys()
    {
        return new List<int>(csv.Keys);
    }

    public static string GetName(int key)
    {
        return CSVMgr.instance.GetString(csv[key].name);
    }

    public static string GetIcon(int key)
    {
        return csv[key].icon;
    }

    public static string GetDesc(int key)
    {
        return CSVMgr.instance.GetString(csv[key].desc);
    }

    public static List<StatType> GetStats(int key)
    {
        return csv[key].stats;
    }

    public static float GetChance(int key)
    {
        return csv[key].chance;
    }

    public static int GetCondition(int key)
    {
        return csv[key].condition;
    }
}
