using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GitHubPortfolio.Services.Models
{
    public class RepositoryModel
    {
        public string Name { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public string? HomepageUrl { get; set; }
        public int StargazersCount { get; set; }
        public int OpenPullRequestsCount { get; set; }
        public DateTimeOffset LastCommitDate { get; set; }
        public Dictionary<string, long> Languages { get; set; } = new Dictionary<string, long>();
    }
}
