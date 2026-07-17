# AI Prompts Used

This document outlines the systematic, production-grade AI prompting sequence used during the 3-hour sprint to extend the Antigravity Event Board application with JWT Authentication, BCrypt Password Security, middleware pipeline integration, and strict Role-Based Authorization.

---

## 1. JWT Authentication (Token Generation & Service Layer)

### The Prompt Used
> "Act as a Senior .NET Security Architect. Write a clean, decoupled JWT Token Generator service for an ASP.NET Core Web API. 
> 
> Create an `IAuthService` and `AuthService` implementation. The service must:
> 1. Accept a `User` entity and generate a JWT token.
> 2. Include standard claims such as User ID (`sub`), Username (`unique_name`), Email (`email`), and Roles (`role`).
> 3. Read JWT settings (Key, Issuer, Audience, and Expiry) strongly-typed from an appsettings configuration block (`JwtSettings`).
> 4. Use the modern `JsonWebTokenHandler` instead of the legacy `JwtSecurityTokenHandler`.
>
> Provide the C# code, DTOs (`LoginRequest`, `AuthResponse`), and the corresponding `appsettings.json` structural block."

### Why This Prompt Was Used
This prompt establishes a distinct service layer (`IAuthService`) for token generation rather than cluttering the controller or endpoint logic. By explicitly requesting `JsonWebTokenHandler` (the default handler for modern .NET), we ensure optimal performance and AOT compatibility.

---

## 2. Password Security (BCrypt Hashing & Verification)

### The Prompt Used
> "Write a secure password utility service for our ASP.NET Core Web API using `BCrypt.Net-Next`. 
> 
> Create a lightweight wrapper interface `IPasswordHasher` and implementation `BCryptPasswordHasher` containing:
> 1. `string HashPassword(string password)` - generates a secure salted hash.
> 2. `bool VerifyPassword(string password, string hashedPassword)` - verifies plain text inputs against the stored hash.
>
> Ensure it is structured to easily register via Dependency Injection in `Program.cs`. Provide instructions on which NuGet package to install."

### Why This Prompt Was Used
Using a generic interface wrapper (`IPasswordHasher`) ensures the authentication service is easily testable via mocking and separates the encryption implementation details from the business logic.

---

## 3. JWT Middleware Configuration (Pipeline Setup)

### The Prompt Used
> "Provide the exact code required in `Program.cs` to register and configure JWT Bearer authentication in an ASP.NET Core API using the `Microsoft.AspNetCore.Authentication.JwtBearer` package.
> 
> Make sure to:
> 1. Bind the `JwtSettings` from `appsettings.json`.
> 2. Configure `TokenValidationParameters` to strictly validate the Issuer, Audience, Lifetime, and the Symmetric Signing Key.
> 3. Override the default 5-minute clock tolerance by setting `ClockSkew` explicitly to `TimeSpan.Zero` or `TimeSpan.FromSeconds(30)`.
> 4. Set `MapInboundClaims = false` to prevent ASP.NET Core from converting standard short JWT claims into long XML schema URIs.
> 5. Correctly position `.UseAuthentication()` and `.UseAuthorization()` in the middleware execution pipeline."

### Why This Prompt Was Used
The middleware pipeline is where most JWT configuration bugs happen (such as 401 Unauthorized errors caused by default long claim-mapping or generous clock skew policies). This prompt enforces strict verification settings out of the gate.

---

## 4. Authorization & Endpoint Protection (Admin Restrictions)

### The Prompt Used
> "Show how to secure our REST endpoints using ASP.NET Core Role-Based Authorization policies.
> 
> Provide a practical code example for an `EventController` (or Minimal API MapGroup) where:
> 1. Reading events (`GET /api/events` and `GET /api/events/{id}`) remains completely public.
> 2. Creating, modifying, or deleting events (`POST`, `PUT`, `DELETE`) is protected using the `[Authorize(Roles = "Admin")]` attribute or policy-based equivalent.
> 3. Provide a clear explanation of how the middleware extracts the role claims from the incoming token to validate the request context."

### Why This Prompt Was Used
This guarantees that reading information remains publicly accessible to all clients, but destructive write/edit operations are securely locked behind the elevated "Admin" role claim parsed directly from the client's JWT payload.