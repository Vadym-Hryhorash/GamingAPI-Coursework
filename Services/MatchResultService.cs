using Data.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Repositories;
using System.Runtime;

namespace Services
{
    public class MatchResultService : IMatchResultService
    {
        private readonly IRepository<MatchResult> _matchRepository;
        private readonly IRepository<Team> _teamRepository;

        private readonly IRepository<Player> _playerRepository;
        public const int MaxScore = 99;

        public MatchResultService(IRepository<MatchResult> matchRepository, IRepository<Team> teamRepository, IRepository<Player> playerRepository)
        {
            _playerRepository = playerRepository;
            _matchRepository = matchRepository;
            _teamRepository = teamRepository;
        }

        public IEnumerable<MatchResult> GetAllMatchResults()
        {
            return _matchRepository.GetAll()
                .OrderByDescending(m => m.PlayedAt)
                .ThenByDescending(m => m.Id)
                .ToList();
        }

        public IEnumerable<MatchResult> GetAllMatchResultsByTeamId(int teamId)
        {
            return _matchRepository.Find(m => m.TeamOneId == teamId || m.TeamTwoId == teamId)
                .OrderByDescending(m => m.PlayedAt)
                .ThenByDescending(m => m.Id)
                .ToList();
        }

        public MatchResult GetMatchResultById(int id)
        {
            var match = _matchRepository.GetById(id);
            if (match == null)
            {
                throw new KeyNotFoundException($"Match with ID: {id} not found.");
            }
            return match;
        }

        public MatchResult CreateMatchResult(MatchResult matchResult)
        {
            if (matchResult.TeamOneId == matchResult.TeamTwoId)
            {
                throw new ArgumentException("Team cant play against themselves.");
            }
            var teamOne = _teamRepository.GetById(matchResult.TeamOneId);
            var teamTwo = _teamRepository.GetById(matchResult.TeamTwoId);

            if (teamOne == null || teamOne.IsDeleted || teamTwo == null || teamTwo.IsDeleted)
            {
                throw new KeyNotFoundException($"Team is not found.");
            }
            ValidateScoreAndDate(matchResult);
            EnsureRosterIsFull(teamOne);
            EnsureRosterIsFull(teamTwo);

            _matchRepository.Add(matchResult);
            _matchRepository.SaveChanges();

            return matchResult;
        }

        public MatchResult UpdateMatchResult(MatchResult matchResult)
        {
            var existingMatch = GetMatchResultById(matchResult.Id);

            if (matchResult.TeamOneId == matchResult.TeamTwoId)
            {
                throw new ArgumentException("Team cant play against themselves.");
            }

            var teamOneExists = _teamRepository.Find(t => t.Id == matchResult.TeamOneId).Any();
            var teamTwoExists = _teamRepository.Find(t => t.Id == matchResult.TeamTwoId).Any();

            if (!teamOneExists || !teamTwoExists)
            {
                throw new KeyNotFoundException("Team cant be found.");
            }
            ValidateScoreAndDate(matchResult);

            existingMatch.TeamOneId = matchResult.TeamOneId;
            existingMatch.TeamTwoId = matchResult.TeamTwoId;
            existingMatch.TeamOneScore = matchResult.TeamOneScore;
            existingMatch.TeamTwoScore = matchResult.TeamTwoScore;
            existingMatch.PlayedAt = matchResult.PlayedAt;

            _matchRepository.Update(existingMatch);
            _matchRepository.SaveChanges();

            return existingMatch;
        }

        public void DeleteMatchResult(int id)
        {
            var match = _matchRepository.GetById(id);
            if (match != null)
            {
                _matchRepository.Delete(match);
                _matchRepository.SaveChanges();
            }
        }

        public void DeleteAllMatchResults()
        {
            _matchRepository.GetAll().ExecuteDelete();
        }

        public TeamStatsViewModel GetTeamStats(int teamId)
        {
            var matches = GetAllMatchResultsByTeamId(teamId)
                .OrderByDescending(m => m.PlayedAt)
                .ToList();

            if (!matches.Any())
            {
                return new TeamStatsViewModel();
            }

            int wins = 0, losses = 0, draws = 0, scored = 0, conceded = 0;

            foreach (var m in matches)
            {
                bool isTeamOne = m.TeamOneId == teamId;
                int teamScore = isTeamOne ? m.TeamOneScore : m.TeamTwoScore;
                int opponentScore = isTeamOne ? m.TeamTwoScore : m.TeamOneScore;

                scored += teamScore;
                conceded += opponentScore;

                if (teamScore > opponentScore) { wins++; }
                else if (teamScore < opponentScore) { losses++; }
                else { draws++; }
            }

            string latestOutcome = GetOutcome(matches[0], teamId);
            int streakCount = matches.TakeWhile(m => GetOutcome(m, teamId) == latestOutcome).Count();

            return new TeamStatsViewModel
            {
                TotalMatches = matches.Count,
                Wins = wins,
                Losses = losses,
                Draws = draws,
                Points = (wins * 3) + draws,
                WinRate = Math.Round((double)wins / matches.Count * 100, 1),
                Scored = scored,
                Conceded = conceded,
                CurrentStreak = $"{streakCount}{latestOutcome}"
            };
        }
        private static void ValidateScoreAndDate(MatchResult m)
        {
            if (m.TeamOneScore < 0 || m.TeamOneScore > MaxScore || m.TeamTwoScore < 0 || m.TeamTwoScore > MaxScore)
            {
                throw new ArgumentException($"Score must be between 0 and {MaxScore}.");
            }

            if (m.PlayedAt > DateTime.Now)
            {
                throw new ArgumentException("Match date cant be in the future.");
            }
        }

        private void EnsureRosterIsFull(Team team)
        {
            if (_playerRepository.Find(p => p.TeamId == team.Id).Count() < PlayerService.MinRosterSize)
            {
                throw new ArgumentException($"Team '{team.Name}' has less than {PlayerService.MinRosterSize} players.");
            }
        }

        private string GetOutcome(MatchResult m, int teamId)
        {
            int myScore = m.TeamOneId == teamId ? m.TeamOneScore : m.TeamTwoScore;
            int oppScore = m.TeamOneId == teamId ? m.TeamTwoScore : m.TeamOneScore;
            if (myScore > oppScore) { return "W"; }
            if (myScore < oppScore) { return "L"; }
            return "D";
        }
    }
}

