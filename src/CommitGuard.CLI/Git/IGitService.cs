namespace CommitGuard.CLI.Git;

public interface IGitService
{
    Task<GitRepositoryInfo> GetRepositoryInfoAsync(
        CancellationToken cancellationToken = default);

    Task<StagedChanges> GetStagedChangesAsync(
        CancellationToken cancellationToken = default);
}