using System.Collections.Generic;

public class PositionData
{
    class CSV
    {
        public readonly Position key;
        public readonly string name;
        public readonly string shortName;
        public readonly int[] weights = new int[8];
        public readonly int share;
        public readonly string sprite;

        public CSV(string[] fields)
        {
            int column = 0;

            key = (Position)int.Parse(fields[column++]);
            name = fields[column++];
            shortName = fields[column++];

            for (int i = 0; i < weights.Length; i++)
            {
                weights[i] = int.Parse(fields[column++]);
            }

            share = int.Parse(fields[column++]);
            sprite = fields[column++];
        }
    }

    static Dictionary<Position, CSV> csv = new Dictionary<Position, CSV>();

    public static void Clear()
    {
        csv.Clear();
    }

    public static void ADD(string[] fields)
    {
        csv.Add((Position)int.Parse(fields[0]), new CSV(fields));
    }

    public static string GetName(Position key)
    {
        return CSVMgr.instance.GetString(csv[key].name);
    }

    public static string GetShortName(Position key)
    {
        return CSVMgr.instance.GetString(csv[key].shortName);
    }

    public static int GetWeight(Position key, StatType stat)
    {
        return csv[key].weights[(int)stat];
    }

    public static int GetShare(Position key)
    {
        return csv[key].share;
    }

    public static string GetSprite(Position key)
    {
        return csv[key].sprite;
    }

    public static string GetMaskSprite(Position key)
    {
        return string.Format("{0}_mask", csv[key].sprite);
    }
}
