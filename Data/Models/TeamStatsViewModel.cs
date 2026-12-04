namespace Data.Models
{
    public class TeamStatsViewModel
    {
        public int TotalMatches { get; set; }
        public int Wins { get; set; }
        public int Losses { get; set; }
        public int Draws { get; set; }
        public int Points { get; set; }
        public double WinRate { get; set; }
        public int Scored { get; set; }
        public int Conceded { get; set; }
        public int ScoreDifference => Scored - Conceded;
        public string CurrentStreak { get; set; } = "-";
    }
}
