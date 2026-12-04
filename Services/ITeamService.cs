using Data.Models;

namespace Services
{
    public interface ITeamService
    {
        public IEnumerable<Team> GetAllTeams();
        public Team GetTeamById(int id);
        public Team CreateTeam(Team team);
        public Team UpdateTeam(Team team);
        public void DeleteTeam(int id);
        public void DeleteAllTeams();
    }
}
