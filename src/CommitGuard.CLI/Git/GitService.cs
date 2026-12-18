
using System.Diagnostics;

namespace CommitGuard.CLI.Git;

public sealed class GitService : IGitService
{
    private readonly string _workingDirectory;

    public GitService()
    {
        _workingDirectory = Directory.GetCurrentDirectory();
    }

    public async Task<GitRepositoryInfo> GetRepositoryInfoAsync(
        CancellationToken cancellationToken = default)
    {
        // Check whether the current directory belongs to a Git repository.
        var rootPath = await ExecuteGitCommandAsync(
            ["rev-parse", "--show-toplevel"],
            cancellationToken);

        if (string.IsNullOrWhiteSpace(rootPath))
        {
            throw new InvalidOperationException(
                "Could not determine the Git repository root.");
        }

        // Get the current branch.
        var branch = await ExecuteGitCommandAsync(
            ["branch", "--show-current"],
            cancellationToken,
            rootPath);

        if (string.IsNullOrWhiteSpace(branch))
        {
            branch = "(detached HEAD)";
        }

        return new GitRepositoryInfo(
            rootPath,
            branch);
    }

    public async Task<StagedChanges> GetStagedChangesAsync(
        CancellationToken cancellationToken = default)
    {
        var repository = await GetRepositoryInfoAsync(
            cancellationToken);

        // Get staged file paths.
        // -z separates paths using null characters,
        // so filenames containing spaces or newlines are handled safely.
        var filesOutput = await ExecuteGitCommandAsync(
            ["diff", "--cached", "--name-only", "-z"],
            cancellationToken,
            repository.RootPath);

        var files = filesOutput
            .Split('\0', StringSplitOptions.RemoveEmptyEntries)
            .ToList();

        if (files.Count == 0)
        {
            return new StagedChanges([], string.Empty);
        }

        // Get the actual staged diff.
        var diff = await ExecuteGitCommandAsync(
            ["diff", "--cached", "--no-ext-diff", "--unified=3"],
            cancellationToken,
            repository.RootPath);

        return new StagedChanges(files, diff);
    }

    private async Task<string> ExecuteGitCommandAsync(
        string[] arguments,
        CancellationToken cancellationToken,
        string? workingDirectory = null)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
            WorkingDirectory = workingDirectory ?? _workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        foreach (var argument in arguments)
        {
            startInfo.ArgumentList.Add(argument);
        }

        using var process = new Process
        {
            StartInfo = startInfo
        };

        process.Start();

        // Read both streams concurrently to avoid blocking.
        var outputTask = process.StandardOutput.ReadToEndAsync(
            cancellationToken);

        var errorTask = process.StandardError.ReadToEndAsync(
            cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var output = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"Git command failed: {error.Trim()}");
        }

        return output.TrimEnd('\r', '\n');
    }
}
