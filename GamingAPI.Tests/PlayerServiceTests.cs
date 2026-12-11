using Data.Models;
using Moq;
using Repositories;
using Services;
using Xunit;

namespace GamingDb.Tests
{
    public class PlayerServiceTests
    {
        private readonly List<Player> _players = new();
        private readonly Mock<IRepository<Player>> _playerRepo;
        private readonly Mock<IRepository<Team>> _teamRepo;
        private readonly PlayerService _service;

        public PlayerServiceTests()
        {
            _playerRepo = TestData.Repo(_players);
            _teamRepo = TestData.Repo(new List<Team>());
            _teamRepo.Setup(r => r.GetById(1)).Returns(TestData.Team(1, "NaVi"));
            _teamRepo.Setup(r => r.GetById(2)).Returns(TestData.Team(2, "Spirit"));
            _service = new PlayerService(_playerRepo.Object, _teamRepo.Object);
        }

        private static Player NewPlayer(string nickname = "s1mple", int age = 25)
        {
            return new Player { Nickname = nickname, Age = age, TeamId = 1 };
        }
            

        [Fact]
        public void AddPlayer_ValidData_SavesPlayer()
        {
            // Arrange
            var player = NewPlayer("  s1mple  ");

            // Act
            var result = _service.AddPlayer(player);

            // Assert
            Assert.NotNull(result);
            Assert.Equal("s1mple", result.Nickname);
            _playerRepo.Verify(r => r.Add(It.Is<Player>(p => p.Nickname == "s1mple" && p.TeamId == 1)), Times.Once);
            _playerRepo.Verify(r => r.SaveChanges(), Times.Once);
        }

        [Theory]
        [InlineData(PlayerService.MinAge)]
        [InlineData(PlayerService.MaxAge)]
        public void AddPlayer_AgeOnBoundary_SavesPlayer(int age)
        {
            // Arrange
            var player = NewPlayer(age: age);

            // Act
            _service.AddPlayer(player);

            // Assert
            _playerRepo.Verify(r => r.Add(player), Times.Once);
        }

        [Theory]
        [InlineData(PlayerService.MinAge - 1)]
        [InlineData(PlayerService.MaxAge + 1)]
        public void AddPlayer_AgeOutOfRange_Throws(int age)
        {
            // Arrange
            var player = NewPlayer(age: age);

            // Act
            Action act = () => _service.AddPlayer(player);

            // Assert
            Assert.Throws<ArgumentException>(act);
            _playerRepo.Verify(r => r.Add(It.IsAny<Player>()), Times.Never);
        }

        [Theory]
        [InlineData(PlayerService.MinNicknameLength)]
        [InlineData(PlayerService.MaxNicknameLength)]
        public void AddPlayer_NicknameLengthOnBoundary_SavesPlayer(int length)
        {
            // Arrange
            var player = NewPlayer(new string('a', length));

            // Act
            var result = _service.AddPlayer(player);

            // Assert
            Assert.Equal(length, result.Nickname.Length);
        }

        [Theory]
        [InlineData(PlayerService.MinNicknameLength - 1)]
        [InlineData(PlayerService.MaxNicknameLength + 1)]
        public void AddPlayer_NicknameLengthOutOfRange_Throws(int length)
        {
            // Arrange
            var player = NewPlayer(new string('a', length));

            // Act
            Action act = () => _service.AddPlayer(player);

            // Assert
            Assert.Throws<ArgumentException>(act);
        }

        [Fact]
        public void AddPlayer_DuplicateNicknameInOtherCase_Throws()
        {
            // Arrange
            _players.Add(new Player { Id = 1, Nickname = "S1mple", Age = 25, TeamId = 2 });

            // Act
            Action act = () => _service.AddPlayer(NewPlayer("s1mple"));

            // Assert
            Assert.Throws<InvalidOperationException>(act);
            _playerRepo.Verify(r => r.SaveChanges(), Times.Never);
        }

        [Fact]
        public void AddPlayer_LastFreePlace_SavesPlayer()
        {
            // Arrange
            _players.AddRange(TestData.Players(1, PlayerService.MaxRosterSize - 1));

            // Act
            _service.AddPlayer(NewPlayer());

            // Assert
            _playerRepo.Verify(r => r.Add(It.IsAny<Player>()), Times.Once);
        }

        [Fact]
        public void AddPlayer_RosterIsFull_Throws()
        {
            // Arrange
            _players.AddRange(TestData.Players(1, PlayerService.MaxRosterSize));

            // Act
            Action act = () => _service.AddPlayer(NewPlayer());

            // Assert
            Assert.Throws<InvalidOperationException>(act);
            _playerRepo.Verify(r => r.Add(It.IsAny<Player>()), Times.Never);
        }

        [Fact]
        public void GetPlayersByTeamId_ReturnsOnlyPlayersOfThatTeam()
        {
            // Arrange
            _players.AddRange(TestData.Players(1, 2));
            _players.AddRange(TestData.Players(2, 1));

            // Act
            var result = _service.GetPlayersByTeamId(1).ToList();

            // Assert
            Assert.NotEmpty(result);
            Assert.Equal(2, result.Count);
            Assert.Contains(_players[0], result);
            Assert.False(result.Any(p => p.TeamId == 2));
        }


        [Fact]
        public void TransferPlayer_ValidTeam_ChangesOnlyChosenPlayer()
        {
            // Arrange
            _players.AddRange(TestData.Players(1, 3));
            var chosen = _players[0];
            _playerRepo.Setup(r => r.GetById(chosen.Id)).Returns(chosen);

            // Act
            _service.TransferPlayer(chosen.Id, 2);

            // Assert
            Assert.NotEqual(1, chosen.TeamId);
            Assert.True(_players.Skip(1).All(p => p.TeamId == 1));
            _playerRepo.Verify(r => r.Update(It.IsAny<Player>()), Times.Exactly(1));
            _playerRepo.Verify(r => r.SaveChanges(), Times.AtMost(1));
        }

        [Fact]
        public void TransferPlayer_SameTeam_Throws()
        {
            // Arrange
            _playerRepo.Setup(r => r.GetById(5)).Returns(new Player { Id = 5, TeamId = 1 });

            // Act
            Action act = () => _service.TransferPlayer(5, 1);

            // Assert
            Assert.Throws<ArgumentException>(act);
            _playerRepo.Verify(r => r.Update(It.IsAny<Player>()), Times.Never);
        }

        [Fact]
        public void TransferPlayer_TargetRosterIsFull_Throws()
        {
            // Arrange
            _players.AddRange(TestData.Players(2, PlayerService.MaxRosterSize));
            var player = new Player { Id = 5, TeamId = 1 };
            _playerRepo.Setup(r => r.GetById(5)).Returns(player);

            // Act
            Action act = () => _service.TransferPlayer(5, 2);

            // Assert
            Assert.Throws<InvalidOperationException>(act);
            Assert.Equal(1, player.TeamId);
        }

        [Fact]
        public void TransferPlayer_UnknownPlayer_Throws()
        {
            // Arrange (no player with Id 999 exists)

            // Act
            Action act = () => _service.TransferPlayer(999, 2);

            // Assert
            Assert.Throws<KeyNotFoundException>(act);
        }
    }
}
