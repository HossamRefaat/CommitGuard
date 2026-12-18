# CommitGuard

**Review Before You Commit.**

CommitGuard is an AI-powered pre-commit code reviewer that analyzes staged Git changes, identifies potential bugs and security vulnerabilities, and generates Conventional Commit messages.

It uses a .NET CLI application to collect staged changes and an n8n workflow to orchestrate AI-powered code reviews.

## Features

- **Automated Code Review:** Analyze staged Git changes before committing.
- **Security Analysis:** Identify potential vulnerabilities such as SQL injection and insecure data handling.
- **Bug Detection:** Identify potential logical errors and problematic code.
- **Clean Code Analysis:** Highlight maintainability and code organization concerns.
- **Performance Review:** Identify potentially inefficient code.
- **Error Handling Review:** Detect missing or inadequate error handling.
- **Structured Findings:** Receive findings with severity, category, file path, line number, explanation, and suggested fix.
- **Conventional Commit Messages:** Generate commit messages based on the actual implementation.
- **Terminal Reports:** Display review summaries and findings directly in the terminal.

## How It Works

1. The developer stages changes using Git.
2. CommitGuard retrieves the staged files and Git diff.
3. The CLI builds a review request containing repository information and staged source code.
4. The request is sent to an n8n webhook.
5. n8n passes the request to an AI model for analysis.
6. The AI returns a structured review response.
7. CommitGuard deserializes the response into C# models.
8. The CLI displays the review results and suggested commit message.

## Technology Stack

| Technology | Purpose |
|---|---|
| C# / .NET 10 | CLI application |
| Git | Retrieve staged changes |
| HttpClient | Communicate with n8n |
| System.Text.Json | JSON serialization and deserialization |
| n8n | Workflow orchestration |
| AI Chat Model | AI-powered code review |
| Structured Output Parser | Enforce structured AI responses |

## Requirements

Before using CommitGuard, make sure you have:

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Git](https://git-scm.com/)
- An n8n instance (cloud or self-hosted).
- An AI provider configured in your n8n workflow.

## Configuration

CommitGuard communicates with n8n through a webhook URL.

Set the following environment variable:

### Linux

```bash
export COMMITGUARD_N8N_WEBHOOK_URL="YOUR_N8N_WEBHOOK_URL"
```

To make the configuration persistent, add it to your `~/.bashrc`:

```bash
echo 'export COMMITGUARD_N8N_WEBHOOK_URL="YOUR_N8N_WEBHOOK_URL"' >> ~/.bashrc

source ~/.bashrc
```

Replace `YOUR_N8N_WEBHOOK_URL` with your actual n8n production webhook URL.

**Note:** The n8n test webhook URL is intended for testing and requires the workflow to be listening for test events. For normal usage, activate the workflow and use its production webhook URL.

## n8n Workflow Setup

Create an n8n workflow with the following nodes:

1. **Webhook**
   - HTTP Method: `POST`
   - Path: `commitguard/review`

2. **Basic LLM Chain**
   - Configure the code review prompt.
   - Enable `Require Specific Output Format`.

3. **Chat Model**
   - Connect a compatible chat model node to the Basic LLM Chain's Model input.
   - Configure the credentials and model required by your chosen provider.

4. **Structured Output Parser**
   - Connect it to the Basic LLM Chain's Output Parser input.
   - Configure a JSON Schema matching the review response.

5. **Code**
   - Normalize and validate the response if needed.

6. **Respond to Webhook**
   - Return the normalized JSON response.

## Expected JSON Response

```json
{
  "summary": "The review identified one security vulnerability.",
  "commitMessage": "feat(users): add user retrieval functionality",
  "findings": [
    {
      "severity": "Critical",
      "category": "Security",
      "filePath": "Services/UserService.cs",
      "lineNumber": 16,
      "problematicCode": "var query = \"SELECT * FROM Users WHERE Id = \" + userId;",
      "explanation": "Concatenating user input directly into a SQL query can expose the application to SQL injection.",
      "suggestedFix": "Use parameterized SQL queries."
    }
  ]
}
```

When no actionable issues are found, the `findings` array should be empty.

## Usage

### 1. Clone the repository

```bash
git clone https://github.com/HossamRefaat/CommitGuard.git

cd CommitGuard
```

### 2. Build the project

```bash
dotnet build src/CommitGuard.CLI
```

### 3. Stage your changes

Inside any Git repository:

```bash
git add .
```

### 4. Run CommitGuard

From the target Git repository:

```bash
dotnet run --project ~/Projects/CommitGuard/src/CommitGuard.CLI -- review
```

Once installed as a global .NET tool, you can simply run:

```bash
commitguard review
```

## Sample Output

```text
==================================
       CommitGuard - Review
==================================

Summary:
The review identified a potential SQL injection vulnerability.

Suggested Commit Message:
feat(users): add user retrieval functionality

Findings:
Found 1 issue(s).

----------------------------------
Finding #1
Severity: Critical
Category: Security
Location: UserService.cs:16

Problematic Code:
var query = "SELECT * FROM Users WHERE Id = " + userId;

Explanation:
Concatenating user input directly into a SQL command string
creates a SQL injection vulnerability.

Suggested Fix:
Use parameterized SQL queries.

----------------------------------
Review completed.
```

## Current Limitations

- Reviews staged Git changes only.
- AI review quality depends on the configured model and prompt.
- Only supported and readable staged files are included in the source-file collection.
- The review depends on a working n8n workflow and AI provider configuration.
- AI findings should be reviewed by a developer before making changes.
- Repository-specific project memory and persistent architectural context are not implemented yet.

## Safety and Privacy

CommitGuard sends staged diffs and readable staged source files to the configured n8n workflow and AI provider.

Before running a review:

- Avoid staging secrets, credentials, private keys, or sensitive data.
- Review what will be sent to the configured external services.
- Configure your n8n credentials securely.
- Do not treat AI-generated findings as a substitute for developer judgment.

CommitGuard does not automatically modify source files, create commits, or push changes.

## Roadmap

- [x] .NET CLI foundation
- [x] Git repository detection
- [x] Retrieve staged Git changes
- [x] Read staged file contents
- [x] Build structured review requests
- [x] n8n webhook integration
- [x] AI-powered code review
- [x] Structured AI responses
- [x] Terminal review reports
- [ ] Improve review accuracy and reduce false positives
- [ ] Build an automated evaluation and testing system
- [ ] Integrate Roslyn analyzers for deterministic C# analysis
- [ ] Add repository-specific project memory
- [ ] Add PostgreSQL-based persistent memory
- [ ] Explore RAG for retrieving project documentation and architectural decisions
- [ ] Support additional programming languages

## Contributing

Contributions, suggestions, and bug reports are welcome.

If you find an issue or have an idea for improvement, feel free to open an issue or submit a pull request.

## License

This project is currently under development. A license has not yet been specified.