
using System.Diagnostics;
using CommitGuard.CLI.Git;

namespace CommitGuard.CLI.FileSystem;

public sealed class LocalFileReader : ILocalFileReader
{
    private const int MaxFileSizeBytes = 1024 * 1024; // 1 MB

    private static readonly HashSet<string> AllowedExtensions =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".cs", ".csx", ".fs", ".vb",
            ".json", ".xml", ".yaml", ".yml",
            ".md", ".txt", ".sql",
            ".js", ".jsx", ".ts", ".tsx",
            ".html", ".css", ".scss",
            ".py", ".java", ".go", ".rs",
            ".cpp", ".h", ".hpp",
            ".sh", ".toml", ".ini",
            ".csproj", ".props", ".targets",
            ".sln", ".config"
        };

    private static readonly HashSet<string> ExcludedDirectories =
        new(StringComparer.OrdinalIgnoreCase)
        {
            ".git",
            "bin",
            "obj",
            "node_modules",
            "dist",
            "build",
            "coverage"
        };

    public async Task<LocalFileReadResult> ReadStagedFilesAsync(
        GitRepositoryInfo repository,
        IReadOnlyList<string> stagedPaths,
        CancellationToken cancellationToken = default)
    {
        var readableFiles = new List<SourceFileContent>();
        var skippedFiles = new List<SkippedFile>();

        foreach (var relativePath in stagedPaths)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var skipReason = GetSkipReason(
                repository.RootPath,
                relativePath);

            if (skipReason is not null)
            {
                skippedFiles.Add(
                    new SkippedFile(relativePath, skipReason));

                continue;
            }

            var content = await ReadStagedContentAsync(
                repository.RootPath,
                relativePath,
                cancellationToken);

            if (content is null)
            {
                skippedFiles.Add(
                    new SkippedFile(
                        relativePath,
                        "File is deleted or does not exist in the staging area."));

                continue;
            }

            if (content.Contains('\0'))
            {
                skippedFiles.Add(
                    new SkippedFile(relativePath, "Binary file detected."));

                continue;
            }

            readableFiles.Add(
                new SourceFileContent(
                    relativePath,
                    Path.GetFullPath(
                        Path.Combine(repository.RootPath, relativePath)),
                    content));
        }

        return new LocalFileReadResult(
            readableFiles,
            skippedFiles);
    }

    private static string? GetSkipReason(
        string repositoryRoot,
        string relativePath)
    {
        if (string.IsNullOrWhiteSpace(relativePath))
            return "Empty file path.";

        if (Path.IsPathRooted(relativePath))
            return "Absolute paths are not allowed.";

        var normalizedPath = relativePath.Replace(
            '\\', '/');

        var segments = normalizedPath.Split(
            '/',
            StringSplitOptions.RemoveEmptyEntries);

        if (segments.Any(segment => segment == ".."))
            return "Path traversal detected.";

        var fullPath = Path.GetFullPath(
            Path.Combine(repositoryRoot, relativePath));

        var root = Path.GetFullPath(repositoryRoot);

        var pathFromRoot = Path.GetRelativePath(root, fullPath);

        if (pathFromRoot == ".." ||
            pathFromRoot.StartsWith(
                $"..{Path.DirectorySeparatorChar}",
                StringComparison.Ordinal))
        {
            return "File is outside the repository.";
        }

        // Exclude generated and dependency directories.
        if (segments.Any(segment =>
                ExcludedDirectories.Contains(segment)))
        {
            return "Generated or dependency directory.";
        }

        var fileName = Path.GetFileName(relativePath);

        // Exclude sensitive files.
        if (IsSensitiveFile(fileName))
            return "Potentially sensitive file.";

        // Exclude generated files.
        if (IsGeneratedFile(fileName))
            return "Generated file.";

        var extension = Path.GetExtension(relativePath);

        if (!AllowedExtensions.Contains(extension))
            return "Unsupported or potentially binary file type.";

        return null;
    }

    private static bool IsSensitiveFile(string fileName)
    {
        var name = fileName.ToLowerInvariant();

        return name == ".env" ||
               name.StartsWith(".env.") ||
               name.EndsWith(".pem") ||
               name.EndsWith(".key") ||
               name.EndsWith(".pfx") ||
               name.EndsWith(".p12") ||
               name.EndsWith(".crt") ||
               name.EndsWith(".cer") ||
               name == "id_rsa" ||
               name == "id_ed25519" ||
               name.Contains("secrets") ||
               name.Contains("credentials") ||
               name.StartsWith("appsettings");
    }

    private static bool IsGeneratedFile(string fileName)
    {
        var name = fileName.ToLowerInvariant();

        return name.EndsWith(".g.cs") ||
               name.EndsWith(".designer.cs") ||
               name.EndsWith(".generated.cs") ||
               name.EndsWith(".min.js") ||
               name.EndsWith(".min.css");
    }

    private static async Task<string?> ReadStagedContentAsync(
        string repositoryRoot,
        string relativePath,
        CancellationToken cancellationToken)
    {
        var startInfo = new ProcessStartInfo
        {
            FileName = "git",
            WorkingDirectory = repositoryRoot,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };

        // Read the version stored in Git's index.
        startInfo.ArgumentList.Add("show");
        startInfo.ArgumentList.Add($":{relativePath}");

        using var process = new Process
        {
            StartInfo = startInfo
        };

        process.Start();

        var outputTask = process.StandardOutput.ReadToEndAsync(
            cancellationToken);

        var errorTask = process.StandardError.ReadToEndAsync(
            cancellationToken);

        await process.WaitForExitAsync(cancellationToken);

        var content = await outputTask;
        var error = await errorTask;

        if (process.ExitCode != 0)
        {
            return null;
        }

        return content;
    }
}
