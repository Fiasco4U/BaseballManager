using System.Collections.Generic;

public class RosterData
{
    class CSV
    {
        public readonly int key;
        public readonly Position position;
        public readonly Position subPosition;
        public readonly bool farm;

        public CSV(string[] fields)
        {
            int column = 0;

            key = int.Parse(fields[column++]);
            position = (Position)int.Parse(fields[column++]);
            subPosition = (Position)int.Parse(fields[column++]);
            farm = int.Parse(fields[column++]) == 1;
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

    public static List<int> GetKeys(bool farm)
    {
        List<int> keys = new List<int>();

        foreach (int key in csv.Keys)
        {
            if (csv[key].farm == farm)
            {
                keys.Add(key);
            }
        }

        return keys;
    }

    public static Position GetPosition(int key)
    {
        return csv[key].position;
    }

    public static Position GetSubPosition(int key)
    {
        return csv[key].subPosition;
    }
}
