using System.Security.Cryptography;
using System.Text;
using CommitGuard.CLI.FileSystem;
using CommitGuard.CLI.Git;

namespace CommitGuard.CLI.Models;

public sealed class ReviewRequestBuilder
{
    public ReviewRequest Build(
        GitRepositoryInfo repository,
        StagedChanges stagedChanges,
        LocalFileReadResult fileResult)
    {
        var repositoryPath = Path.GetFullPath(repository.RootPath);

        var repositoryId = GenerateRepositoryId(repositoryPath);

        var files = fileResult.Files
            .Select(file => new ReviewFile(
                file.RelativePath,
                file.Content))
            .ToList();

        return new ReviewRequest(
            RepositoryId: repositoryId,
            RepositoryPath: repositoryPath,
            Branch: repository.CurrentBranch,
            ChangedFilePaths: stagedChanges.Files,
            Diff: stagedChanges.Diff,
            Files: files
        );
    }

    private static string GenerateRepositoryId(string repositoryPath)
    {
        var normalizedPath = repositoryPath
            .TrimEnd(Path.DirectorySeparatorChar);

        var bytes = Encoding.UTF8.GetBytes(normalizedPath);
        var hash = SHA256.HashData(bytes);

        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}