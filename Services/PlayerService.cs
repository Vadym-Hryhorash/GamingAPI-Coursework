using Data.Models;
using Repositories;

namespace Services
{
    public class PlayerService : IPlayerService
    {
        public const int MinRosterSize = 3;
        public const int MaxRosterSize = 5;
        public const int MinAge = 16;
        public const int MaxAge = 45;
        public const int MinNicknameLength = 2;
        public const int MaxNicknameLength = 20;

        private readonly IRepository<Player> _playerRepository;
        private readonly IRepository<Team> _teamRepository;

        public PlayerService(IRepository<Player> playerRepository, IRepository<Team> teamRepository)
        {
            _playerRepository = playerRepository;
            _teamRepository = teamRepository;
        }

        public IEnumerable<Player> GetPlayersByTeamId(int teamId)
        {
            return _playerRepository.Find(p => p.TeamId == teamId)
                .OrderBy(p => p.Nickname)
                .ToList();
        }

        public Player AddPlayer(Player player)
        {
            var nickname = player.Nickname?.Trim() ?? "";
            if (nickname.Length < MinNicknameLength || nickname.Length > MaxNicknameLength)
            {
                throw new ArgumentException($"Nickname must have minimum {MinNicknameLength} and maximum {MaxNicknameLength} characters.");
            }
            if (player.Age < MinAge || player.Age > MaxAge)
            {
                throw new ArgumentException($"Player age must be between {MinAge} and {MaxAge} years.");
            }

            EnsureTeamCanAcceptPlayer(player.TeamId);

            if (_playerRepository.Find(p => p.Nickname.ToLower() == nickname.ToLower()).Any())
            {
                throw new InvalidOperationException($"Player with nickname: '{nickname}' already exists.");
            }

            player.Nickname = nickname;
            _playerRepository.Add(player);
            _playerRepository.SaveChanges();
            return player;
        }

        public void TransferPlayer(int playerId, int newTeamId)
        {
            var player = GetPlayerById(playerId);
            if (player.TeamId == newTeamId)
            {
                throw new ArgumentException("Player is already in this team.");
            }

            EnsureTeamCanAcceptPlayer(newTeamId);

            player.TeamId = newTeamId;
            _playerRepository.Update(player);
            _playerRepository.SaveChanges();
        }

        public void DeletePlayer(int id)
        {
            var player = GetPlayerById(id);
            _playerRepository.Delete(player);
            _playerRepository.SaveChanges();
        }

        private Player GetPlayerById(int id)
        {
            var player = _playerRepository.GetById(id);
            if (player == null)
            {
                throw new KeyNotFoundException($"Player with ID: {id} not found.");
            }
            return player;
        }

        private void EnsureTeamCanAcceptPlayer(int teamId)
        {
            var team = _teamRepository.GetById(teamId);
            if (team == null || team.IsDeleted)
            {
                throw new KeyNotFoundException("Team is not found.");
            }
            if (_playerRepository.Find(p => p.TeamId == teamId).Count() >= MaxRosterSize)
            {
                throw new InvalidOperationException($"Team cant consist of more than {MaxRosterSize} players.");
            }
        }
    }
}
