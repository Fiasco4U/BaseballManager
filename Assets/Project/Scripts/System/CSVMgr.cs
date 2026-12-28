using UnityEngine;

public class CSVMgr : Singleton<CSVMgr>
{
    static readonly string[] CSVList = { "StringData", "ConstValue", "NameData", "PositionData", "RosterData", "TeamData", "TrainingData", "PitchData" };

    public void LoadCSV()
    {
        for (int i = 0; i < CSVList.Length; i++)
        {
            TextAsset textAsset = Resources.Load<TextAsset>(string.Format("CSV/{0}", CSVList[i]));
            string[] lines = textAsset.text.Split(new char[] { '\r', '\n' }, System.StringSplitOptions.RemoveEmptyEntries);

            LoadCSV(CSVList[i], lines);
        }
    }

    void LoadCSV(string csvName, string[] lines)
    {
        switch (csvName)
        {
            case "StringData":
                StringData.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    StringData.ADD(lines[i].Split(new char[] { ',' }, 2));
                }
                break;
            case "ConstValue":
                ConstValue.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    ConstValue.ADD(lines[i].Split(','));
                }
                break;
            case "NameData":
                NameData.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    NameData.ADD(lines[i].Split(','));
                }
                break;
            case "PositionData":
                PositionData.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    PositionData.ADD(lines[i].Split(','));
                }
                break;
            case "RosterData":
                RosterData.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    RosterData.ADD(lines[i].Split(','));
                }
                break;
            case "TeamData":
                TeamData.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    TeamData.ADD(lines[i].Split(','));
                }
                break;
            case "TrainingData":
                TrainingData.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    TrainingData.ADD(lines[i].Split(','));
                }
                break;
            case "PitchData":
                PitchData.Clear();

                for (int i = 1; i < lines.Length; i++)
                {
                    PitchData.ADD(lines[i].Split(','));
                }
                break;
        }
    }

    public string GetString(string key, params object[] parameters)
    {
        return string.Format(StringData.GetString(key), parameters);
    }
}
