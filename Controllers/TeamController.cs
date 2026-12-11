using Data.Models;
using Microsoft.AspNetCore.Mvc;
using Services;
using System.Diagnostics;
using System.Globalization;

namespace Controllers
{
    public class TeamController : Controller
    {
        private readonly ITeamService _teamService;
        private readonly IMatchResultService _matchResultService;
        private readonly IPlayerService _playerService;
        public string? sortBy = null;

        public TeamController(ITeamService teamService, IMatchResultService matchResultService, IPlayerService playerService)
        {
            _playerService = playerService;
            _teamService = teamService;
            _matchResultService = matchResultService;
        }

        [HttpGet]
        public IActionResult Index(string sortBy)
        {
            var teams = _teamService.GetAllTeams().ToList();
            var statsDictionary = teams.ToDictionary(
                t => t.Id,
                t => _matchResultService.GetTeamStats(t.Id)
            );

            if (sortBy == "wins")
            {
                teams = teams
                    .OrderByDescending(t => statsDictionary[t.Id].Wins)
                    .ThenByDescending(t => statsDictionary[t.Id].WinRate)
                    .ToList();
            }

            ViewBag.TeamStats = statsDictionary;
            ViewBag.CurrentSort = sortBy;
            return View(teams);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            try
            {
                Team team = _teamService.GetTeamById(id);
                ViewBag.Stats = _matchResultService.GetTeamStats(id);
                ViewBag.Players = _playerService.GetPlayersByTeamId(id);
                ViewBag.OtherTeams = _teamService.GetAllTeams().Where(t => t.Id != id).ToList();
                return View(team);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpGet]
        public IActionResult MatchResults(int id)
        {
            try
            {
                Team team = _teamService.GetTeamById(id);
                ViewBag.Team = team;
                ViewBag.TeamNames = _teamService.GetAllTeams().ToDictionary(t => t.Id, t => t.Name);

                IEnumerable<MatchResult> matchResults = _matchResultService.GetAllMatchResultsByTeamId(id);
                return View(matchResults);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        public IActionResult Create(Team team)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = $"Form error: {GetModelErrors()}";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                _teamService.CreateTeam(team);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Edit(int id, Team team)
        {
            if (id != team.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = $"Form error: {GetModelErrors()}";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                _teamService.UpdateTeam(team);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        public IActionResult Delete(int id)
        {
            try
            {
                _teamService.DeleteTeam(id);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult DeleteAll()
        {
            try
            {
                _teamService.DeleteAllTeams();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        private string GetModelErrors()
        {
            return string.Join(" | ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
        }
    }
}
