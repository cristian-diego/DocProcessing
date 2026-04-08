# Prompt 003 - Implementation Kickoff

## Prompt

Ok, ensure we will use the skill /dotnet-best-practices for everything we need to implement.

And about the agents, let's double the agents, 2 agents for backend, 2 for frontend, 2 for QA as well.
So this way we can be more assertive.

## Decisions

- Use /dotnet-best-practices skill as guidance for all implementation
- 6 parallel agents: 2 backend, 2 frontend, 2 QA
- Agent distribution:
  - Backend Agent 1: Solution structure + Data layer + EF Core + Services
  - Backend Agent 2: API endpoints + SignalR + Serilog + Ollama integration
  - Frontend Agent 1: Blazor project setup + Dashboard + Upload pages
  - Frontend Agent 2: Process detail page + SignalR client + Real-time updates
  - QA Agent 1: Test data generation + Integration tests
  - QA Agent 2: Playwright E2E tests + Docker Compose + Documentation

## AI Tool

- Claude Code (Claude Opus 4.6) via CLI
- /dotnet-best-practices skill referenced for implementation patterns
