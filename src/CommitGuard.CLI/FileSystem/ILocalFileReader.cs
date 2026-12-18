using CommitGuard.CLI.Git;

namespace CommitGuard.CLI.FileSystem;

public interface ILocalFileReader
{
    Task<LocalFileReadResult> ReadStagedFilesAsync(
        GitRepositoryInfo repository,
        IReadOnlyList<string> stagedPaths,
        CancellationToken cancellationToken = default);
}