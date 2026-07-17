# AI Prompts Used

This document contains the AI prompts used during the testing, coverage improvement, and UAT activities for the EventBoard application.

---

# Prompt 1 – Test Coverage Analysis and UAT Generation

You are a Senior .NET QA Automation Engineer, Software Test Engineer, and Technical Documentation Specialist.

Your task is to analyze my existing Event Board solution and complete all activities required for test coverage improvement and User Acceptance Testing (UAT).

PROJECT CONTEXT

The application is an ASP.NET Core Event Board system built using:

- .NET 8
- ASP.NET Core Web API
- Entity Framework Core
- SQL Server
- JWT Authentication
- Role-Based Authorization (Admin/User)
- Swagger
- xUnit Testing
- Coverlet for Code Coverage

GOALS

1. Measure current code coverage using Coverlet.
2. Identify services/controllers with low coverage.
3. Generate and implement additional tests.
4. Increase line coverage toward or above 80%.
5. Create detailed UAT scripts.
6. Build a professional UAT Plan document.
7. Rank test scenarios by business risk.

[Prompt continued exactly as used during implementation]

---

# Prompt 2 – Unit and Integration Test Implementation

You are a Senior .NET Test Automation Engineer specializing in ASP.NET Core applications.

Analyze my EventBoard solution and implement a complete testing strategy.

Requirements:

- Use xUnit as the testing framework.
- Use Moq for mocking dependencies.
- Create unit tests for EventService.
- Create unit tests for JwtTokenService.
- Create integration tests using WebApplicationFactory.
- Follow Arrange-Act-Assert structure.
- Use descriptive test names.
- Cover success paths, validation failures, exception handling, authorization failures, and edge cases.
- Generate helper classes where necessary.
- Ensure compatibility with .NET 8.
- Use Coverlet-compatible testing practices.
- Target minimum 80% coverage for the selected services.

Deliverables:

1. EventServiceTests.cs
2. JwtTokenServiceTests.cs
3. IntegrationTests/EventsApiTests.cs
4. CustomWebApplicationFactory.cs
5. Test authentication helpers
6. Coverage verification instructions
7. Coverage improvement recommendations

Generate production-quality test code that follows clean architecture and existing project conventions.
