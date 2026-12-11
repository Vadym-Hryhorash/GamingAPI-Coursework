using Data.Models;
using Repositories;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace Services
{
    public class TeamService : ITeamService
    {
        private IRepository<Team> _repository;
        private readonly IRepository<Player> _playerRepository;
        public TeamService(IRepository<Team> repository, IRepository<Player> playerRepository)
        {
            _playerRepository = playerRepository;
            _repository = repository;
        }

        public IEnumerable<Team> GetAllTeams()
        {
            return _repository.GetAll().ToList();
        }

        public Team GetTeamById(int id)
        {
            Team team = _repository.GetById(id);
            if (team == null)
            {
                throw new KeyNotFoundException($"Team with ID: {id} is not found.");
            }
            return team;
        }

        public Team CreateTeam(Team team)
        {
            team.Name = team.Name.Trim();
            if (string.IsNullOrWhiteSpace(team.Name))
            {
                throw new ArgumentException("Team name cant be empty.");
            }
            else if (_repository.Find(t => t.Name.ToLower() == team.Name.ToLower()).Any())
            {
                throw new InvalidOperationException($"Team with name '{team.Name}' already exists.");
            }
            team.CreatedAt = DateTime.UtcNow;
            _repository.Add(team);
            _repository.SaveChanges();
            return team;
        }

        public Team UpdateTeam(Team team)
        {
            if (string.IsNullOrWhiteSpace(team.Name))
            {
                throw new ArgumentException("Team name cant be empty.");
            }
            else if (_repository.Find(t => t.Name.ToLower() == team.Name.ToLower() && t.Id != team.Id).Any())
            {
                throw new InvalidOperationException("This name is already taken by other team.");
            }

            Team existingTeam = GetTeamById(team.Id);
            existingTeam.Name = team.Name;
            _repository.Update(existingTeam);
            _repository.SaveChanges();

            return existingTeam;
        }

        public void DeleteTeam(int id)
        {
            Team team = _repository.GetById(id);

            if (team != null && !team.IsDeleted)
            {
                team.IsDeleted = true;
                _repository.Update(team);
                foreach (var player in _playerRepository.Find(p => p.TeamId == id).ToList())
                {
                    _playerRepository.Delete(player);
                }
                _repository.SaveChanges();
            }

        }

        public void DeleteAllTeams()
        {
            _playerRepository.GetAll().ExecuteDelete();
            _repository.GetAll().ExecuteUpdate(t => t.SetProperty(team => team.IsDeleted, true));
        }
    }
}