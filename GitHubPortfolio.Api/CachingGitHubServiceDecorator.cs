using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using GitHubPortfolio.Services.Interfaces; // עבור IGitHubService
using GitHubPortfolio.Services.Models; // עבור RepositoryModel
using GitHubPortfolio.Services.Implementations; // **עבור GitHubService**
using Microsoft.Extensions.Caching.Memory; // עבור IMemoryCache

namespace GitHubPortfolio.Api
{
    public class CachingGitHubServiceDecorator : IGitHubService
    {
        private readonly IGitHubService _decorated;
        private readonly IMemoryCache _cache;
        private readonly GitHubService _rawService; // גישה לשירות הלא-מעוצב לבדיקת פעילות אחרונה
        private const string CacheKey = "UserPortfolioCache";
        private const string LastActivityCacheKey = "LastActivityDateCache";


        public CachingGitHubServiceDecorator(IGitHubService decorated, IMemoryCache cache, GitHubService rawService)
        {
            _decorated = decorated;
            _cache = cache;
            _rawService = rawService; // ה-GitHubService המקורי 
        }

        // --------------------------------------------------------------------------------
        // יישום GetPortfolio עם Caching ואימות עדכון (האתגר)
        // --------------------------------------------------------------------------------
        public async Task<IEnumerable<RepositoryModel>> GetPortfolioAsync()
        {
            // 1. נסה לשלוף מה-Cache
            if (_cache.TryGetValue(CacheKey, out IEnumerable<RepositoryModel>? portfolio))
            {
                // 2. בדוק אם ה-Cache עדיין טרי
                if (_cache.TryGetValue(LastActivityCacheKey, out DateTimeOffset lastCachedActivityDate))
                {
                    // 3. שלוף את הפעילות האחרונה בפועל מ-GitHub
                    // שימוש ב-_rawService כדי למנוע קריאה רקורסיבית אם היינו מעצבים אותו גם ב-Decorator
                    var lastActivityDate = await _rawService.GetLastActivityDateAsync();

                    // 4. אם הפעילות החדשה לא מאוחרת יותר מהפעילות שנשמרה - החזר מה-Cache
                    if (lastActivityDate == null || lastActivityDate <= lastCachedActivityDate)
                    {
                        return portfolio!;
                    }

                    // 5. אם התבצעה פעילות חדשה - יש להמשיך לשליפה מחדש
                }
                else
                {
                    // אם אין מידע על פעילות אחרונה ב-Cache, נמשיך לשליפה מחדש (שלב 6)
                }
            }

            // 6. שלוף מחדש (השירות המעוצב הוא ה-GitHubService המקורי)
            var freshPortfolio = await _decorated.GetPortfolioAsync();

            // 7. שלוף את תאריך הפעילות האחרון שוב (כדי לשמור אותו כערך חדש)
            var freshLastActivity = await _rawService.GetLastActivityDateAsync();

            // 8. שמור ב-Cache: הפורטפוליו ותאריך הפעילות האחרונה (לצורך אימות)
            // שימוש באופציות ללא זמן תפוגה מוחלט, התפוגה היא באמצעות בדיקת העדכון.
            var cacheOptions = new MemoryCacheEntryOptions
            {
                // ניתן להוסיף Sliding Expiration אם רוצים למחוק פריט לא-פעיל
            };

            _cache.Set(CacheKey, freshPortfolio, cacheOptions);
            if (freshLastActivity.HasValue)
            {
                // ניתן להגדיר זמן תפוגה קצר יותר לערך זה למקרה שאין פעילות בכלל
                _cache.Set(LastActivityCacheKey, freshLastActivity.Value, TimeSpan.FromMinutes(10));
            }

            return freshPortfolio;
        }

        // --------------------------------------------------------------------------------
        // יישום SearchRepositories (לא נדרש Cache)
        // --------------------------------------------------------------------------------
        public Task<IEnumerable<RepositoryModel>> SearchRepositoriesAsync(string? repoName, string? language, string? username)
        {
            // פונקציה זו מחפשת מידע ציבורי שמשתנה כל הזמן, לכן אין טעם לשמור ב-Cache
            return _decorated.SearchRepositoriesAsync(repoName, language, username);
        }
    }
}
