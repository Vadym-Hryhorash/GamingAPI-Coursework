using Data.Models;
using Moq;
using Repositories;
using Services;
using Xunit;

namespace GamingDb.Tests
{
    public class TeamServiceTests
    {
        private readonly List<Team> _teams = new() { TestData.Team(1, "NaVi") };
        private readonly List<Player> _players = TestData.Players(1, 3);
        private readonly Mock<IRepository<Team>> _teamRepo;
        private readonly Mock<IRepository<Player>> _playerRepo;
        private readonly TeamService _service;

        public TeamServiceTests()
        {
            _teamRepo = TestData.Repo(_teams);
            _playerRepo = TestData.Repo(_players);
            _service = new TeamService(_teamRepo.Object, _playerRepo.Object);
        }

        [Fact]
        public void CreateTeam_UniqueName_SavesTeam()
        {
            // Arrange
            var team = new Team { Name = "Spirit" };

            // Act
            var result = _service.CreateTeam(team);

            // Assert
            Assert.NotEqual(default, result.CreatedAt);
            _teamRepo.Verify(r => r.Add(team), Times.Once);
        }

        [Theory]
        [InlineData("")]
        [InlineData("   ")]
        public void CreateTeam_EmptyName_Throws(string name)
        {
            // Arrange
            var team = new Team { Name = name };

            // Act
            Action act = () => _service.CreateTeam(team);

            // Assert
            Assert.Throws<ArgumentException>(act);
        }

        [Theory]
        [InlineData("navi")]
        [InlineData("NaVi ")]
        public void CreateTeam_DuplicateName_Throws(string name)
        {
            // Arrange
            var team = new Team { Name = name };

            // Act
            Action act = () => _service.CreateTeam(team);

            // Assert
            Assert.Throws<InvalidOperationException>(act);
            _teamRepo.Verify(r => r.Add(It.IsAny<Team>()), Times.Never);
        }

        [Fact]
        public void DeleteTeam_ExistingTeam_MarksDeletedAndRemovesPlayers()
        {
            // Arrange
            _teamRepo.Setup(r => r.GetById(1)).Returns(_teams[0]);

            // Act
            _service.DeleteTeam(1);

            // Assert
            Assert.True(_teams[0].IsDeleted);
            _playerRepo.Verify(r => r.Delete(It.IsAny<Player>()), Times.Exactly(3));
        }

        [Fact]
        public void GetTeamById_UnknownId_Throws()
        {
            // Arrange
            _teamRepo.Setup(r => r.GetById(99)).Returns((Team)null!);

            // Act
            Action act = () => _service.GetTeamById(99);

            // Assert
            Assert.Throws<KeyNotFoundException>(act);
        }
    }
}
