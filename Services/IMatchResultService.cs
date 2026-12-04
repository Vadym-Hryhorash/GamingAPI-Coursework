using Data.Models;

namespace Services
{
    public interface IMatchResultService
    {
        public IEnumerable<MatchResult> GetAllMatchResults();
        public IEnumerable<MatchResult> GetAllMatchResultsByTeamId(int teamId);
        public MatchResult GetMatchResultById(int id);
        public MatchResult CreateMatchResult(MatchResult matchResult);
        public MatchResult UpdateMatchResult(MatchResult matchResult);
        public void DeleteMatchResult(int id);
        public void DeleteAllMatchResults();
        public TeamStatsViewModel GetTeamStats(int teamId);

    }
}
