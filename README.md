# TicketAssistant

# TicketAssistant

A small prototype exploring how to integrate LLMs into business applications with .NET: an HR helpdesk API that **classifies support tickets** and **answers policy questions using RAG**, with validation and automated AI testing.

Built as a hands-on learning project. Runs fully locally and free with [Ollama](https://ollama.com). The HR policies in `/Policies` are fictional.

## Features

### 1. Ticket classification: `POST /tickets/classify`

- Sorts a ticket into **Payroll, Leave, Benefits, IT or Other**
- Structured prompt (role, task, rules, format), temperature 0, JSON output
- **Output validation:** only allowed categories are accepted; invalid, uncertain or low-confidence answers are flagged `needsHumanReview`
- **Prompt-injection defence:** user text is fenced and treated as data; tested with an injection ticket

### 2. Policy answers with RAG: `POST /policies/ask`

- Policy documents are **chunked** by paragraph and **embedded** with `nomic-embed-text` at startup
- Questions are embedded and matched by **cosine similarity** (in-memory vector search, top 3)
- The LLM answers **only from the retrieved sources**, with **citations**
- Answers citing files that were not retrieved are rejected; if the policies don't cover the question, it replies _"I couldn't find that in the HR policies."_

## Testing

| Type                               | What it checks                                                           | Command                                       |
| ---------------------------------- | ------------------------------------------------------------------------ | --------------------------------------------- |
| **Unit tests**                     | Validator, classifier with a mocked `IChatClient`, cosine similarity     | `dotnet test --filter "Category!=Evaluation"` |
| **Evaluation tests** (real models) | Golden dataset accuracy (≥ 80%), retrieval hit rate, hallucination check | `dotnet test --filter "Category=Evaluation"`  |

Evaluations are tagged separately so fast unit tests can run on every commit, and evaluations before a release.

## Tech stack

.NET 10 minimal API · Microsoft.Extensions.AI (`IChatClient`, `IEmbeddingGenerator`) · OllamaSharp · llama3.2 · nomic-embed-text · xUnit · Moq

## Run locally

```bash
ollama pull llama3.2
ollama pull nomic-embed-text
dotnet run --project TicketAssistant.Api
```

```bash
curl -X POST http://localhost:5124/tickets/classify \
  -H "Content-Type: application/json" \
  -d '{"text":"My holiday pay is wrong on my November payslip"}'

curl -X POST http://localhost:5124/policies/ask \
  -H "Content-Type: application/json" \
  -d '{"question":"How many days of compassionate leave do I get?"}'
```

## Taking it to production on Azure

Because the code depends on `IChatClient` and `IEmbeddingGenerator`, switching providers is a configuration change.

| Prototype               | Production on Azure                                             |
| ----------------------- | --------------------------------------------------------------- |
| Ollama models           | Azure OpenAI (Microsoft Foundry) chat and embedding deployments |
| In-memory vector search | Azure AI Search with hybrid search and re-ranking               |
| Local policy files      | Blob Storage or SharePoint, re-indexed via Event Grid           |
| Local API               | Azure Container Apps behind API Management                      |
| No authentication       | Entra ID, managed identity, RBAC                                |
| Console logs            | Application Insights with OpenTelemetry                         |
| Manual test runs        | Evaluation suite as a CI quality gate                           |

## Next steps

Hybrid search, tool calling (e.g. leave balance) with validation in code, LLM-as-a-judge groundedness scoring, and Service Bus for high-volume processing.
