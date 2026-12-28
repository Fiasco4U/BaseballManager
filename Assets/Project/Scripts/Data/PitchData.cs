using System.Collections.Generic;
using System.Globalization;

public class PitchData
{
    class CSV
    {
        public readonly int key;
        public readonly string name;
        public readonly float zone;
        public readonly float whiff;
        public readonly float chase;
        public readonly float hit;
        public readonly float wild;
        public readonly float weight;
        public readonly float speed;

        public CSV(string[] fields)
        {
            int column = 0;

            key = int.Parse(fields[column++]);
            name = fields[column++];
            zone = float.Parse(fields[column++], CultureInfo.InvariantCulture);
            whiff = float.Parse(fields[column++], CultureInfo.InvariantCulture);
            chase = float.Parse(fields[column++], CultureInfo.InvariantCulture);
            hit = float.Parse(fields[column++], CultureInfo.InvariantCulture);
            wild = float.Parse(fields[column++], CultureInfo.InvariantCulture);
            weight = float.Parse(fields[column++], CultureInfo.InvariantCulture);
            speed = float.Parse(fields[column++], CultureInfo.InvariantCulture);
        }
    }

    public const int Fastball = 1;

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

    public static float GetZone(int key)
    {
        return csv[key].zone;
    }

    public static float GetWhiff(int key)
    {
        return csv[key].whiff;
    }

    public static float GetChase(int key)
    {
        return csv[key].chase;
    }

    public static float GetHit(int key)
    {
        return csv[key].hit;
    }

    public static float GetWild(int key)
    {
        return csv[key].wild;
    }

    public static float GetWeight(int key)
    {
        return csv[key].weight;
    }

    public static float GetSpeed(int key)
    {
        return csv[key].speed;
    }
}
