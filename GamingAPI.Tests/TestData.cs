using System.Linq.Expressions;
using Data.Models;
using Moq;
using Repositories;

namespace GamingDb.Tests
{
    internal static class TestData
    {
        public static Mock<IRepository<T>> Repo<T>(List<T> items) where T : class
        {
            var mock = new Mock<IRepository<T>>();
            mock.Setup(r => r.GetAll()).Returns(() => items.AsQueryable());
            mock.Setup(r => r.Find(It.IsAny<Expression<Func<T, bool>>>()))
                .Returns((Expression<Func<T, bool>> e) => items.AsQueryable().Where(e));
            return mock;
        }

        public static Team Team(int id, string name) => new Team { Id = id, Name = name };

        public static List<Player> Players(int teamId, int count)
        {
            return Enumerable.Range(1, count).Select(i => new Player { 
                    Id = teamId * 100 + i,
                    Nickname = $"player{teamId}_{i}",
                    Age = 20,
                    TeamId = teamId
                }).ToList();
        }
        public static MatchResult Match(int teamOne, int teamTwo, int scoreOne, int scoreTwo, int day = 1) =>
            new MatchResult
            {
                TeamOneId = teamOne,
                TeamTwoId = teamTwo,
                TeamOneScore = scoreOne,
                TeamTwoScore = scoreTwo,
                PlayedAt = new DateTime(2025, 1, day)
            };
    }
}
