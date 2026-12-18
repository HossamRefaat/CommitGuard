using CommitGuard.CLI.Git;
using CommitGuard.CLI.FileSystem;
using CommitGuard.CLI.Models;
using CommitGuard.CLI.Services;

if (args.Length == 0 || args[0] == "--help")
{
    ShowHelp();
    return;
}

switch (args[0].ToLowerInvariant())
{
    case "review":
        await ReviewAsync();
        break;

    case "--version":
        Console.WriteLine("CommitGuard v0.1.0");
        break;

    default:
        Console.WriteLine($"Unknown command: {args[0]}");
        ShowHelp();
        break;
}

static async Task ReviewAsync()
{
    try
    {
        IGitService gitService = new GitService();

        var repository = await gitService.GetRepositoryInfoAsync();
        var stagedChanges = await gitService.GetStagedChangesAsync();

        Console.WriteLine("CommitGuard - Git Information");
        Console.WriteLine("-----------------------------");
        Console.WriteLine($"Repository: {repository.RootPath}");
        Console.WriteLine($"Branch: {repository.CurrentBranch}");

        if (!stagedChanges.HasChanges)
        {
            Console.WriteLine("\nNo staged changes found.");
            return;
        }

        Console.WriteLine("\nStaged Files:");

        foreach (var file in stagedChanges.Files)
        {
            Console.WriteLine($"- {file}");
        }

        Console.WriteLine("\nStaged Diff:");
        Console.WriteLine(stagedChanges.Diff);

        ILocalFileReader fileReader = new LocalFileReader();

        var fileResult = await fileReader.ReadStagedFilesAsync(
            repository,
            stagedChanges.Files);

        Console.WriteLine("\nReadable Files:");

        foreach (var file in fileResult.Files)
        {
            Console.WriteLine($"\nFile: {file.FullPath}");
            Console.WriteLine("Content:");
            Console.WriteLine(file.Content);
        }

        if (fileResult.SkippedFiles.Count > 0)
        {
            Console.WriteLine("\nSkipped Files:");

            foreach (var file in fileResult.SkippedFiles)
            {
                Console.WriteLine($"- {file.Path}: {file.Reason}");
            }
        }

        var requestBuilder = new ReviewRequestBuilder();

        var reviewRequest = requestBuilder.Build(
            repository,
            stagedChanges,
            fileResult);

        Console.WriteLine("\nReview Request Prepared");
        Console.WriteLine("-----------------------");
        Console.WriteLine($"Repository ID: {reviewRequest.RepositoryId}");
        Console.WriteLine($"Repository Path: {reviewRequest.RepositoryPath}");
        Console.WriteLine($"Branch: {reviewRequest.Branch}");

        Console.WriteLine("\nChanged File Paths:");

        foreach (var filePath in reviewRequest.ChangedFilePaths)
        {
            Console.WriteLine($"- {filePath}");
        }

        Console.WriteLine($"\nDiff Length: {reviewRequest.Diff.Length} characters");
        Console.WriteLine($"Readable Files: {reviewRequest.Files.Count}");

        var webhookUrl = Environment.GetEnvironmentVariable(
            "COMMITGUARD_N8N_WEBHOOK_URL");

        if (string.IsNullOrWhiteSpace(webhookUrl))
        {
            Console.WriteLine("\nn8n webhook URL is not configured.");
            Console.WriteLine(
                "Set COMMITGUARD_N8N_WEBHOOK_URL before running CommitGuard.");
            return;
        }

        using var httpClient = new HttpClient
        {
            Timeout = TimeSpan.FromSeconds(60)
        };

        IN8nReviewService n8nService = new N8nReviewService(
            httpClient,
            webhookUrl);

        Console.WriteLine("\nSending review request to n8n...");

        var review = await n8nService.SendReviewRequestAsync(
            reviewRequest);

        DisplayReview(review);
    }
    catch (Exception ex)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine($"\nError: {ex.Message}");
        Console.ResetColor();
    }
}

static void DisplayReview(ReviewResponse review)
{
    Console.WriteLine("\n");
    Console.WriteLine("==================================");
    Console.WriteLine("       CommitGuard - Review");
    Console.WriteLine("==================================");

    Console.WriteLine("\nSummary:");
    Console.WriteLine(review.Summary);

    Console.WriteLine("\nSuggested Commit Message:");

    Console.ForegroundColor = ConsoleColor.Cyan;
    Console.WriteLine(review.CommitMessage);
    Console.ResetColor();

    Console.WriteLine("\nFindings:");

    if (review.Findings.Count == 0)
    {
        Console.ForegroundColor = ConsoleColor.Green;
        Console.WriteLine("No issues found. Your staged changes look good!");
        Console.ResetColor();
        return;
    }

    Console.WriteLine($"Found {review.Findings.Count} issue(s).");

    for (var i = 0; i < review.Findings.Count; i++)
    {
        var finding = review.Findings[i];

        Console.WriteLine("\n----------------------------------");
        Console.WriteLine($"Finding #{i + 1}");

        PrintSeverity(finding.Severity);

        Console.WriteLine($"Category: {finding.Category}");

        var location = finding.LineNumber.HasValue
            ? $"{finding.FilePath}:{finding.LineNumber}"
            : finding.FilePath;

        Console.WriteLine($"Location: {location}");

        Console.WriteLine("\nProblematic Code:");
        Console.WriteLine(finding.ProblematicCode);

        Console.WriteLine("\nExplanation:");
        Console.WriteLine(finding.Explanation);

        Console.WriteLine("\nSuggested Fix:");
        Console.WriteLine(finding.SuggestedFix);
    }

    Console.WriteLine("\n----------------------------------");
    Console.WriteLine("Review completed.");
}

static void PrintSeverity(string severity)
{
    Console.Write("Severity: ");

    Console.ForegroundColor = severity.ToLowerInvariant() switch
    {
        "critical" => ConsoleColor.Red,
        "high" => ConsoleColor.DarkRed,
        "medium" => ConsoleColor.Yellow,
        "low" => ConsoleColor.Cyan,
        _ => ConsoleColor.Gray
    };

    Console.WriteLine(severity);
    Console.ResetColor();
}

static void ShowHelp()
{
    Console.WriteLine("""
        CommitGuard - AI-Powered Pre-Commit Code Reviewer

        Usage:
          commitguard <command>

        Commands:
          review       Review staged Git changes
          --version    Display version
          --help       Display help
        """);
}