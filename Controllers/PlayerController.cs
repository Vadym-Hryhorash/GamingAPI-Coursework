using Data.Models;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace Controllers
{
    public class PlayerController : Controller
    {
        private readonly IPlayerService _playerService;

        public PlayerController(IPlayerService playerService)
        {
            _playerService = playerService;
        }

        [HttpPost]
        public IActionResult Create(Player player)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Form error: " + string.Join(" | ", ModelState.Values
                    .SelectMany(v => v.Errors)
                    .Select(e => e.ErrorMessage));
                return RedirectToTeam(player.TeamId);
            }

            return Execute(() => _playerService.AddPlayer(player), player.TeamId);
        }

        [HttpPost]
        public IActionResult Transfer(int id, int teamId, int newTeamId)
        {
            return Execute(() => _playerService.TransferPlayer(id, newTeamId), teamId);
        }

        [HttpPost]
        public IActionResult Delete(int id, int teamId)
        {
            return Execute(() => _playerService.DeletePlayer(id), teamId);
        }

        private IActionResult Execute(Action action, int teamId)
        {
            try
            {
                action();
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToTeam(teamId);
        }

        private IActionResult RedirectToTeam(int teamId)
        {
            return RedirectToAction("Details", "Team", new { id = teamId });
        }
    }
}
