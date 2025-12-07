using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GitHubPortfolio.Services.Models;
using Octokit;

namespace GitHubPortfolio.Services.Interfaces
{
    public interface IGitHubService
    {
        // מחזירה את רשימת ה-repositories שלך
        Task<IEnumerable<RepositoryModel>> GetPortfolioAsync();

        // מבצעת חיפוש כללי ב-GitHub
        Task<IEnumerable<RepositoryModel>> SearchRepositoriesAsync(
            string? repoName,
            string? language,
            string? username);
    }
}
