using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace GitHubPortfolio.Services.Configuration
{
    public class GitHubOptions
    {
        public const string GitHubOptionsSection = "GitHubOptions";

        public string Username { get; set; } = string.Empty;
        public string PersonalAccessToken { get; set; } = string.Empty;
    }
}
