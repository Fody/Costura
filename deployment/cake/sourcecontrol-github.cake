//-------------------------------------------------------------

public class GitHubSourceControl : ISourceControl
{
    public GitHubSourceControl(BuildContext buildContext)
    {
        BuildContext = buildContext;

        ApiKey = buildContext.BuildServer.GetVariable("GitHubApiKey", buildContext.General.Repository.Password, showValue: false);
        if (string.IsNullOrWhiteSpace(ApiKey))
        {
            ApiKey = buildContext.BuildServer.GetVariable("GITHUB_TOKEN", showValue: false);
        }

        OwnerName = buildContext.BuildServer.GetVariable("GitHubOwnerName", showValue: true);
        ProjectName = buildContext.BuildServer.GetVariable("GitHubProjectName", showValue: true);

        if (string.IsNullOrWhiteSpace(OwnerName) || string.IsNullOrWhiteSpace(ProjectName))
        {
            var repository = buildContext.BuildServer.GetVariable("GITHUB_REPOSITORY", showValue: true);
            if (!string.IsNullOrWhiteSpace(repository))
            {
                var parts = repository.Split('/');
                if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                {
                    throw new InvalidOperationException("GITHUB_REPOSITORY must be in the format 'owner/repository'.");
                }

                if (string.IsNullOrWhiteSpace(OwnerName))
                {
                    OwnerName = parts[0];
                }

                if (string.IsNullOrWhiteSpace(ProjectName))
                {
                    ProjectName = parts[1];
                }
            }
        }

        if (!string.IsNullOrWhiteSpace(ApiKey) &&
            !string.IsNullOrWhiteSpace(OwnerName) &&
            !string.IsNullOrWhiteSpace(ProjectName))
        {
            IsAvailable = true;
        }
    }

    public BuildContext BuildContext { get; private set; }

    public string ApiKey { get; set; }
    public string OwnerName { get; set; }
    public string ProjectName { get; set; }

    public string OwnerAndProjectName 
    {
        get { return $"{OwnerName}/{ProjectName}"; }
    }

    public bool IsAvailable { get; private set; }

    public async Task MarkBuildAsPendingAsync(string context, string description)
    {
        UpdateStatus(GitHubStatusState.Pending, context, description);
    }
    
    public async Task MarkBuildAsFailedAsync(string context, string description)
    {
        UpdateStatus(GitHubStatusState.Failure, context, description);
    }
    
    public async Task MarkBuildAsSucceededAsync(string context, string description)
    {
        UpdateStatus(GitHubStatusState.Success, context, description);
    }

    private void UpdateStatus(GitHubStatusState state, string context, string description)
    {
        if (!IsAvailable)
        {
            return;
        }

        BuildContext.CakeContext.Information("Updating GitHub status to '{0}' | '{1}'", state, description);

        var commitSha = BuildContext.General.Repository.CommitId;

        // Note: UserName is not really required, use string.Empty, then only api key is needed
        BuildContext.CakeContext.GitHubStatus(string.Empty, ApiKey, OwnerName, ProjectName, commitSha, new GitHubStatusSettings
        {
            State = state,
            TargetUrl = null,// "url-to-build-server",
            Description = description,
            Context = $"Cake - {context}"
        });
    }
}