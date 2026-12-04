namespace Data.Models
{
    public class MatchResult
    {
        public int Id { get; set; }
        public int TeamOneId { get; set; }
        public int TeamTwoId { get; set; }
        public int TeamOneScore { get; set; }
        public int TeamTwoScore { get; set; }
        public DateTime PlayedAt { get; set; }

    }
}
