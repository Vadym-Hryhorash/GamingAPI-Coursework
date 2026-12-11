using Data.Models;

namespace Services
{
    public interface IPlayerService
    {
        IEnumerable<Player> GetPlayersByTeamId(int teamId);
        Player AddPlayer(Player player);
        void TransferPlayer(int playerId, int newTeamId);
        void DeletePlayer(int id);
    }
}
