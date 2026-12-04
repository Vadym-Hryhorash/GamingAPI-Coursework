using Data.Models;
using Microsoft.AspNetCore.Mvc;
using Services;

namespace Controllers
{
    public class MatchResultController : Controller
    {
        private readonly IMatchResultService _matchResultService;
        private readonly ITeamService _teamService;

        public MatchResultController(IMatchResultService matchResultService, ITeamService teamService)
        {
            _matchResultService = matchResultService;
            _teamService = teamService;
        }

        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.TeamNames = GetTeamNamesDictionary();
            IEnumerable<MatchResult> matchResults = _matchResultService.GetAllMatchResults();
            return View(matchResults);
        }

        [HttpGet]
        public IActionResult Details(int id)
        {
            try
            {
                MatchResult match = _matchResultService.GetMatchResultById(id);
                ViewBag.TeamNames = GetTeamNamesDictionary();
                return View(match);
            }
            catch (KeyNotFoundException)
            {
                return NotFound();
            }
        }

        [HttpPost]
        public IActionResult Create(MatchResult matchResult)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = $"Помилка форми: {GetModelErrors()}";
                return RedirectToAction(nameof(Index));
            }

            try
            {
                matchResult.PlayedAt = DateTime.SpecifyKind(matchResult.PlayedAt, DateTimeKind.Utc);
                _matchResultService.CreateMatchResult(matchResult);
            }
            catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public IActionResult Edit(int id, MatchResult matchResult)
        {
            if (id != matchResult.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = $"Помилка форми: {GetModelErrors()}";
                return RedirectToAction(nameof(Details), new { id });
            }

            try
            {
                matchResult.PlayedAt = DateTime.SpecifyKind(matchResult.PlayedAt, DateTimeKind.Utc);
                _matchResultService.UpdateMatchResult(matchResult);
            }
            catch (Exception ex) when (ex is ArgumentException or KeyNotFoundException)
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
                _matchResultService.DeleteMatchResult(id);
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
                _matchResultService.DeleteAllMatchResults();
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }
            return RedirectToAction(nameof(Index));
        }

        private Dictionary<int, string> GetTeamNamesDictionary()
        {
            return _teamService.GetAllTeams().ToDictionary(t => t.Id, t => t.Name);
        }

        private string GetModelErrors()
        {
            return string.Join(" | ", ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage));
        }
    }
}
