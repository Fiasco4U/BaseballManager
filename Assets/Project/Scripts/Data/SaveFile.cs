using System;
using System.Collections.Generic;

[Serializable]
public class SaveFile
{
    [Serializable]
    public class Player
    {
        public string name;
        public int age;
        public int team;
        public Position position;
        public Position subPosition;
        public int potential;
        public int condition;
        public bool farm;
        public int injury;
        public int rest;
        public int salary;
        public int mental;
        public int service;
        public int agentCount;
        public AgentGrade grade;
        public bool agent;
        public int agentSalary;
        public int[] stats;
        public int[] records;
        public int[] careers;
        public int[] prizes;
        public int[] pitchTypes;
        public int[] pitchOffsets;
    }

    [Serializable]
    public class History
    {
        public int year;
        public int champion;
        public int first;
        public int firstWin;
        public int firstLoss;
        public int team;
        public int rank;
        public int win;
        public int loss;
        public int draw;
        public List<string> awardNames = new List<string>();
        public List<string> awardValues = new List<string>();
        public List<int> awardTeams = new List<int>();
        public List<string> prizeNames = new List<string>();
        public List<string> prizeValues = new List<string>();
        public List<int> prizeTeams = new List<int>();
    }

    [Serializable]
    public class Team
    {
        public int key;
        public int win;
        public int loss;
        public int draw;
        public int runFor;
        public int runAgainst;
        public int starter;
        public int money;
        public int agentSign;
        public int[] finances;
        public List<int> players;
        public List<int> pitchers;
        public int[] lineup;
        public Position[] positions;
    }

    [Serializable]
    public class Game
    {
        public int day;
        public int away;
        public int home;
        public int awayScore;
        public int homeScore;
        public bool played;
    }

    [Serializable]
    public class Series
    {
        public int round;
        public int high;
        public int low;
        public int highWin;
        public int lowWin;
        public int gameCount;
    }

    [Serializable]
    public class PostGame
    {
        public int round;
        public int away;
        public int home;
        public int awayScore;
        public int homeScore;
    }

    public int version;
    public uint randomState;
    public int year;
    public int day;
    public int userTeam;
    public int training;
    public bool autoTraining;
    public bool autoEntry;
    public int starter;
    public List<Player> players = new List<Player>();
    public List<Team> teams = new List<Team>();
    public List<Game> games = new List<Game>();
    public List<Series> series = new List<Series>();
    public List<PostGame> postGames = new List<PostGame>();
    public int champion;
    public List<int> draftOrder = new List<int>();
    public List<int> draftPicks = new List<int>();
    public bool agentStarted;
    public int agentLimit;
    public int agentTotal;
    public List<int> agentSigns = new List<int>();
    public List<int> agentClaims = new List<int>();
    public List<int> agentTeams = new List<int>();
    public List<History> histories = new List<History>();
}
