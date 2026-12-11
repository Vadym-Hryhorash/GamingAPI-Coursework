using Data.Models;
using Moq;
using Repositories;
using Services;
using Xunit;

namespace GamingDb.Tests
{
    public class MatchResultServiceTests
    {
        private readonly List<MatchResult> _matches = new();
        private readonly List<Player> _players = new();
        private readonly Mock<IRepository<MatchResult>> _matchRepo;
        private readonly Mock<IRepository<Team>> _teamRepo;
        private readonly Mock<IRepository<Player>> _playerRepo;
        private readonly MatchResultService _service;

        public MatchResultServiceTests()
        {
            _matchRepo = TestData.Repo(_matches);
            _teamRepo = TestData.Repo(new List<Team>());
            _playerRepo = TestData.Repo(_players);
            _teamRepo.Setup(r => r.GetById(1)).Returns(TestData.Team(1, "NaVi"));
            _teamRepo.Setup(r => r.GetById(2)).Returns(TestData.Team(2, "Spirit"));
            _service = new MatchResultService(_matchRepo.Object, _teamRepo.Object, _playerRepo.Object);
        }

        private void FillRosters(int teamOneCount, int teamTwoCount)
        {
            _players.AddRange(TestData.Players(1, teamOneCount));
            _players.AddRange(TestData.Players(2, teamTwoCount));
        }


        [Fact]
        public void CreateMatchResult_MinimalRosters_SavesMatch()
        {
            // Arrange
            FillRosters(PlayerService.MinRosterSize, PlayerService.MinRosterSize);
            var match = TestData.Match(1, 2, 16, 10);

            // Act
            var result = _service.CreateMatchResult(match);

            // Assert
            Assert.NotNull(result);
            _matchRepo.Verify(r => r.Add(match), Times.Once);
            _matchRepo.Verify(r => r.SaveChanges(), Times.AtLeastOnce);
        }

        [Fact]
        public void CreateMatchResult_NotEnoughPlayers_Throws()
        {
            // Arrange
            FillRosters(PlayerService.MinRosterSize, PlayerService.MinRosterSize - 1);

            // Act
            Action act = () => _service.CreateMatchResult(TestData.Match(1, 2, 1, 0));

            // Assert
            Assert.Throws<ArgumentException>(act);
            _matchRepo.Verify(r => r.Add(It.IsAny<MatchResult>()), Times.Never);
        }

        [Fact]
        public void CreateMatchResult_SameTeam_Throws()
        {
            // Arrange
            var match = TestData.Match(1, 1, 1, 0);

            // Act
            Action act = () => _service.CreateMatchResult(match);

            // Assert
            Assert.Throws<ArgumentException>(act);
        }

        [Theory]
        [InlineData(0)]
        [InlineData(MatchResultService.MaxScore)]
        public void CreateMatchResult_ScoreOnBoundary_SavesMatch(int score)
        {
            // Arrange
            FillRosters(PlayerService.MinRosterSize, PlayerService.MinRosterSize);

            // Act
            _service.CreateMatchResult(TestData.Match(1, 2, score, score));

            // Assert
            _matchRepo.Verify(r => r.Add(It.Is<MatchResult>(m => m.TeamOneScore == score)), Times.Once);
        }

        [Theory]
        [InlineData(-1)]
        [InlineData(MatchResultService.MaxScore + 1)]
        public void CreateMatchResult_ScoreOutOfRange_Throws(int score)
        {
            // Arrange
            FillRosters(PlayerService.MinRosterSize, PlayerService.MinRosterSize);

            // Act
            Action act = () => _service.CreateMatchResult(TestData.Match(1, 2, score, 0));

            // Assert
            Assert.Throws<ArgumentException>(act);
        }

        [Fact]
        public void CreateMatchResult_DateInFuture_Throws()
        {
            // Arrange
            FillRosters(PlayerService.MinRosterSize, PlayerService.MinRosterSize);
            var match = TestData.Match(1, 2, 1, 0);
            match.PlayedAt = DateTime.Now.AddDays(1);

            // Act
            Action act = () => _service.CreateMatchResult(match);

            // Assert
            Assert.Throws<ArgumentException>(act);
        }


        [Fact]
        public void GetTeamStats_MixedResults_CalculatesValues()
        {
            // Arrange
            _matches.Add(TestData.Match(1, 2, 10, 5, day: 1));
            _matches.Add(TestData.Match(2, 1, 7, 7, day: 2));
            _matches.Add(TestData.Match(2, 1, 9, 3, day: 3));

            // Act
            var stats = _service.GetTeamStats(1);

            // Assert
            Assert.Equal(3, stats.TotalMatches);
            Assert.Equal(1, stats.Wins);
            Assert.Equal(1, stats.Draws);
            Assert.Equal(1, stats.Losses);
            Assert.Equal(4, stats.Points);
            Assert.Equal(33.3, stats.WinRate);
            Assert.Equal(-1, stats.ScoreDifference);
        }

        [Fact]
        public void GetTeamStats_LatestMatchesWon_ReturnsWinStreak()
        {
            // Arrange
            _matches.Add(TestData.Match(1, 2, 0, 5, day: 1));
            _matches.Add(TestData.Match(1, 2, 5, 0, day: 2));
            _matches.Add(TestData.Match(2, 1, 0, 5, day: 3));

            // Act
            var stats = _service.GetTeamStats(1);

            // Assert
            Assert.Equal("2W", stats.CurrentStreak);
        }

        [Fact]
        public void GetTeamStats_NoMatches_ReturnsEmptyStats()
        {
            // Arrange (no matches added to _matches list)

            // Act
            var stats = _service.GetTeamStats(1);

            // Assert
            Assert.Equal(0, stats.TotalMatches);
            Assert.Equal("-", stats.CurrentStreak);
            Assert.Empty(_service.GetAllMatchResultsByTeamId(1));
        }

        [Fact]
        public void GetMatchResultById_UnknownId_Throws()
        {
            // Arrange
            _matchRepo.Setup(r => r.GetById(99)).Returns((MatchResult)null!);

            // Act
            Action act = () => _service.GetMatchResultById(99);

            // Assert
            Assert.Throws<KeyNotFoundException>(act);
        }
    }
}
