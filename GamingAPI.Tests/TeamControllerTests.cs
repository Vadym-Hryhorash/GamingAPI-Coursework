using Controllers;
using Data.Models;
using Microsoft.AspNetCore.Mvc;
using Moq;
using Services;
using Xunit;

namespace GamingDb.Tests
{
    public class TeamControllerTests
    {
        private readonly Mock<ITeamService> _teamService = new();
        private readonly Mock<IMatchResultService> _matchService = new();
        private readonly TeamController _controller;

        public TeamControllerTests()
        {
            _teamService.Setup(s => s.GetAllTeams()).Returns(new List<Team>
            {
                TestData.Team(1, "A"), TestData.Team(2, "B"), TestData.Team(3, "C")
            });
            SetupStats(1, wins: 1, winRate: 50);
            SetupStats(2, wins: 3, winRate: 60);
            SetupStats(3, wins: 3, winRate: 75);
            _controller = new TeamController(_teamService.Object, _matchService.Object, new Mock<IPlayerService>().Object);
        }

        private void SetupStats(int teamId, int wins, double winRate)
        {
            _matchService.Setup(s => s.GetTeamStats(teamId))
                .Returns(new TeamStatsViewModel { Wins = wins, WinRate = winRate });
        }
        private List<int> GetIds(string sortBy)
        {
            var view = (ViewResult)_controller.Index(sortBy);
            return ((IEnumerable<Team>)view.Model!).Select(t => t.Id).ToList();
        }

        [Fact]
        public void Index_SortByWins_OrdersByWinsThenWinRate()
        {
            // Arrange
            var expected = new List<int> { 3, 2, 1 };

            // Act
            var actual = GetIds("wins");

            // Assert
            Assert.Equal(expected, actual);
        }

        [Fact]
        public void Index_UnknownSort_KeepsOriginalOrder()
        {
            // Arrange
            var sorted = new List<int> { 3, 2, 1 };

            // Act
            var actual = GetIds("abc");

            // Assert
            Assert.NotEqual(sorted, actual);
            Assert.Equal(new List<int> { 1, 2, 3 }, actual);
        }
    }
}
