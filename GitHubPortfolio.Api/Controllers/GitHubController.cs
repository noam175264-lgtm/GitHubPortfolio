using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using GitHubPortfolio.Services.Interfaces;
using GitHubPortfolio.Services.Models;
using Microsoft.AspNetCore.Mvc;

namespace GitHubPortfolio.Api.Controllers
{
    [ApiController]
    [Route("[controller]")]
    public class GitHubController : ControllerBase
    {
        private readonly IGitHubService _gitHubService;

        public GitHubController(IGitHubService gitHubService)
        {
            _gitHubService = gitHubService;
        }

        // --------------------------------------------------------------------------------
        // יישום GetPortfolio - שליפת תיק העבודות האישי
        // --------------------------------------------------------------------------------
        [HttpGet("portfolio")]
        [ProducesResponseType(typeof(IEnumerable<RepositoryModel>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetPortfolio()
        {
            var portfolio = await _gitHubService.GetPortfolioAsync();
            return Ok(portfolio);
        }

        // --------------------------------------------------------------------------------
        // יישום SearchRepositories - חיפוש ציבורי
        // --------------------------------------------------------------------------------
        [HttpGet("search")]
        [ProducesResponseType(typeof(IEnumerable<RepositoryModel>), StatusCodes.Status200OK)]
        public async Task<IActionResult> SearchRepositories(
            [FromQuery] string? repoName,
            [FromQuery] string? language,
            [FromQuery] string? username)
        {
            var results = await _gitHubService.SearchRepositoriesAsync(repoName, language, username);
            return Ok(results);
        }
    }
}
