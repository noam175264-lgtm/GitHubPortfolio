using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GitHubPortfolio.Services.Configuration;
using GitHubPortfolio.Services.Interfaces;
using GitHubPortfolio.Services.Models;
using Microsoft.Extensions.Options;
using Octokit;

namespace GitHubPortfolio.Services.Implementations
{
    public class GitHubService : IGitHubService
    {
        private readonly GitHubClient _client;
        private readonly string _username;

        public GitHubService(IOptions<GitHubOptions> options)
        {
            var config = options.Value;
            _username = config.Username;

            if (string.IsNullOrEmpty(config.PersonalAccessToken))
            {
                _client = new GitHubClient(new ProductHeaderValue("GitHubPortfolioApp"));
            }
            else
            {
                var productInformation = new ProductHeaderValue("GitHubPortfolioApp");
                var credentials = new Credentials(config.PersonalAccessToken);
                _client = new GitHubClient(productInformation) { Credentials = credentials };
            }
        }

        // --------------------------------------------------------------------------------
        // יישום SearchRepositories (עם סינון קפדני בקוד)
        // --------------------------------------------------------------------------------
        public async Task<IEnumerable<RepositoryModel>> SearchRepositoriesAsync(
            string? repoName,
            string? language,
            string? username)
        {
            IEnumerable<RepositoryModel> finalResults;

            // בדיקה: האם המשתמש ביקש רק שם משתמש, ללא שם ריפו וללא שפה?
            bool isSimpleUserSearch = !string.IsNullOrEmpty(username) &&
                                      string.IsNullOrEmpty(repoName) &&
                                      string.IsNullOrEmpty(language);

            if (isSimpleUserSearch)
            {
                // נתיב 1: שליפה מלאה דרך GetAllForUser
                var repos = await _client.Repository.GetAllForUser(username);
                finalResults = await GetExtendedRepoDataAsync(repos);
            }
            else
            {
                // נתיב 2: חיפוש מתקדם (Search)
                var queryParts = new List<string>();

                if (!string.IsNullOrEmpty(username))
                    queryParts.Add($"user:{username}");

                if (!string.IsNullOrEmpty(repoName))
                    queryParts.Add($"{repoName} in:name");

                if (!string.IsNullOrEmpty(language))
                    queryParts.Add($"language:\"{language}\"");

                if (!queryParts.Any())
                    return new List<RepositoryModel>();

                var queryString = string.Join(" ", queryParts);

                var request = new SearchRepositoriesRequest(queryString)
                {
                    SortField = RepoSearchSort.Stars,
                    Order = SortDirection.Descending
                };

                try
                {
                    var result = await _client.Search.SearchRepo(request);
                    // ממירים את התוצאות למודל שלנו
                    finalResults = await GetExtendedRepoDataAsync(result.Items);
                }
                catch (Exception)
                {
                    return new List<RepositoryModel>();
                }
            }

            // -----------------------------------------------------------
            // *** התיקון הסופי: סינון קפדני בקוד (Client-Side) ***
            // -----------------------------------------------------------
            // כעת יש לנו את הרשימה המלאה עם כל השפות בפועל (נשלפו ב-GetExtendedRepoDataAsync).
            // אם המשתמש ביקש שפה ספציפית, נבדוק ידנית שהיא אכן קיימת במילון השפות של המודל.

            if (!string.IsNullOrEmpty(language))
            {
                finalResults = finalResults.Where(repo =>
                    repo.Languages != null &&
                    repo.Languages.Keys.Any(k => k.Equals(language, StringComparison.OrdinalIgnoreCase))
                ).ToList();
            }

            // סינון נוסף אופציונלי: לוודא ששם ה-Repo מכיל את מה שחיפשנו (למקרים של Fuzzy Search)
            if (!string.IsNullOrEmpty(repoName))
            {
                finalResults = finalResults.Where(repo =>
                    repo.Name.Contains(repoName, StringComparison.OrdinalIgnoreCase)
                ).ToList();
            }

            return finalResults;
        }

        // --------------------------------------------------------------------------------
        // יישום GetPortfolio
        // --------------------------------------------------------------------------------
        public async Task<IEnumerable<RepositoryModel>> GetPortfolioAsync()
        {
            if (string.IsNullOrEmpty(_username))
            {
                throw new InvalidOperationException("שם משתמש לא הוגדר להצגת פורטפוליו.");
            }

            var repos = await _client.Repository.GetAllForUser(_username);

            // שימוש בפונקציית העזר כדי למלא את כל הפרטים
            return await GetExtendedRepoDataAsync(repos);
        }

        // --------------------------------------------------------------------------------
        // פונקציית עזר פרטית - ממלאת את הנתונים החסרים (שפות, קומיטים וכו')
        // פותרת את שכפול הקוד ומבטיחה שגם בחיפוש יחזרו כל הנתונים
        // --------------------------------------------------------------------------------
        private async Task<IEnumerable<RepositoryModel>> GetExtendedRepoDataAsync(IEnumerable<Repository> repos)
        {
            var results = new List<RepositoryModel>();

            foreach (var repo in repos)
            {
                var model = new RepositoryModel
                {
                    Name = repo.Name,
                    Description = repo.Description,
                    Url = repo.HtmlUrl,
                    HomepageUrl = repo.Homepage,
                    StargazersCount = repo.StargazersCount,
                };

                // שליפת שפות קוד
                try
                {
                    var languages = await _client.Repository.GetAllLanguages(repo.Owner.Login, repo.Name);
                    model.Languages = languages.ToDictionary(l => l.Name, l => l.NumberOfBytes);
                }
                catch { /* התעלמות אם נכשל שליפת שפות */ }

                // שליפת קומיט אחרון
                try
                {
                    var commits = await _client.Repository.Commit.GetAll(repo.Owner.Login, repo.Name, new ApiOptions { PageSize = 1, PageCount = 1 });

                    if (commits.Any())
                    {
                        model.LastCommitDate = commits.First().Commit.Author.Date;
                    }
                    else
                    {
                        model.LastCommitDate = repo.CreatedAt;
                    }
                }
                catch (NotFoundException)
                {
                    model.LastCommitDate = repo.CreatedAt;
                }
                catch (Octokit.ApiException ex) when (ex.Message.Contains("Git Repository is empty"))
                {
                    model.LastCommitDate = repo.CreatedAt;
                }

                // שליפת Pull Requests
                try
                {
                    var pullRequests = await _client.PullRequest.GetAllForRepository(repo.Owner.Login, repo.Name, new PullRequestRequest { State = ItemStateFilter.Open });
                    model.OpenPullRequestsCount = pullRequests.Count;
                }
                catch { /* התעלמות */ }

                results.Add(model);
            }

            return results;
        }

        // --------------------------------------------------------------------------------
        // פונקציית עזר לפעילות אחרונה
        // --------------------------------------------------------------------------------
        public async Task<DateTimeOffset?> GetLastActivityDateAsync()
        {
            if (string.IsNullOrEmpty(_username)) return null;
            try
            {
                var events = await _client.Activity.Events.GetAllUserPerformed(_username, new ApiOptions { PageSize = 1, PageCount = 1 });
                return events.FirstOrDefault()?.CreatedAt;
            }
            catch
            {
                return null;
            }
        }
    }
}