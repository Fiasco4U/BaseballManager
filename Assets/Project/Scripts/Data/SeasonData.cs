using System.Collections.Generic;

public class SeasonData
{
    class Data
    {
        public int day;
        public int away;
        public int home;
        public int awayScore;
        public int homeScore;
        public bool played;
    }

    static List<Data> data = new List<Data>();
    static int year;
    static int day;
    static int dayCount;
    static int userTeam;
    static int training = 1;
    static bool autoTraining = true;
    static bool autoEntry = true;
    static int starter;

    public static void Reset()
    {
        data.Clear();

        day = 0;
        dayCount = 0;
        starter = 0;
    }

    public static void GetSave(SaveFile file)
    {
        while (file.games.Count < data.Count)
        {
            file.games.Add(new SaveFile.Game());
        }

        while (file.games.Count > data.Count)
        {
            file.games.RemoveAt(file.games.Count - 1);
        }

        for (int i = 0; i < data.Count; i++)
        {
            Data game = data[i];
            SaveFile.Game save = file.games[i];

            save.day = game.day;
            save.away = game.away;
            save.home = game.home;
            save.awayScore = game.awayScore;
            save.homeScore = game.homeScore;
            save.played = game.played;
        }

        file.year = year;
        file.day = day;
        file.userTeam = userTeam;
        file.training = training;
        file.autoTraining = autoTraining;
        file.autoEntry = autoEntry;
        file.starter = starter;
    }

    public static void SetSave(SaveFile file)
    {
        Reset();

        for (int i = 0; i < file.games.Count; i++)
        {
            SaveFile.Game save = file.games[i];

            AddGame(save.day, save.away, save.home);

            data[i].awayScore = save.awayScore;
            data[i].homeScore = save.homeScore;
            data[i].played = save.played;
        }

        year = file.year;
        day = file.day;
        userTeam = file.userTeam;
        training = file.training;
        autoTraining = file.autoTraining;
        autoEntry = file.autoEntry;
        starter = file.starter;
    }

    public static int GetStarter()
    {
        return starter;
    }

    public static void SetStarter(int player)
    {
        starter = player;
    }

    public static bool IsCreated()
    {
        return data.Count > 0;
    }

    public static void AddGame(int day, int away, int home)
    {
        Data game = new Data();

        game.day = day;
        game.away = away;
        game.home = home;

        data.Add(game);

        if (day + 1 > dayCount)
        {
            dayCount = day + 1;
        }
    }

    public static List<int> GetGameKeys(int day)
    {
        List<int> keys = new List<int>();

        for (int i = 0; i < data.Count; i++)
        {
            if (data[i].day == day)
            {
                keys.Add(i);
            }
        }

        return keys;
    }

    public static int GetUserGameKey(int day)
    {
        for (int i = 0; i < data.Count; i++)
        {
            if (data[i].day == day && (data[i].away == userTeam || data[i].home == userTeam))
            {
                return i;
            }
        }

        return -1;
    }

    public static int GetAway(int key)
    {
        return data[key].away;
    }

    public static int GetHome(int key)
    {
        return data[key].home;
    }

    public static int GetAwayScore(int key)
    {
        return data[key].awayScore;
    }

    public static int GetHomeScore(int key)
    {
        return data[key].homeScore;
    }

    public static bool IsPlayed(int key)
    {
        return data[key].played;
    }

    public static void SetResult(int key, int awayScore, int homeScore)
    {
        data[key].awayScore = awayScore;
        data[key].homeScore = homeScore;
        data[key].played = true;
    }

    public static int GetYear()
    {
        return year;
    }

    public static void SetYear(int year)
    {
        SeasonData.year = year;
    }

    public static int GetDay()
    {
        return day;
    }

    public static void SetDay(int day)
    {
        SeasonData.day = day;
    }

    public static int GetDayCnt()
    {
        return dayCount;
    }

    public static bool IsEnd()
    {
        return day >= dayCount;
    }

    public static int GetUserTeam()
    {
        return userTeam;
    }

    public static void SetUserTeam(int userTeam)
    {
        SeasonData.userTeam = userTeam;
    }

    public static int GetTraining()
    {
        return training;
    }

    public static void SetTraining(int training)
    {
        SeasonData.training = training;
    }

    public static bool IsAutoEntry()
    {
        return autoEntry;
    }

    public static void SetAutoEntry(bool autoEntry)
    {
        SeasonData.autoEntry = autoEntry;
    }

    public static bool IsAutoTraining()
    {
        return autoTraining;
    }

    public static void SetAutoTraining(bool autoTraining)
    {
        SeasonData.autoTraining = autoTraining;
    }
}
