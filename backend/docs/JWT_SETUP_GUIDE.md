# JWT Token Service Setup Guide

## Overview
This project uses JWT (JSON Web Tokens) for authentication. Tokens are generated with user claims (Id, Email, Role) using HS256 algorithm with a 1-hour expiration.

## Configuration

### Local Development (appsettings.Development.json)

The JWT configuration is stored in `appsettings.Development.json`:

```json
{
  "Jwt": {
	"SecretKey": "your-super-secret-key-min-32-characters-long-change-this!!!",
	"Issuer": "EventBoardApi",
	"Audience": "EventBoardClient",
	"ExpirationMinutes": 60
  }
}
```

**IMPORTANT:** 
- ⚠️ **NEVER commit `appsettings.Development.json` to source control** (already added to .gitignore)
- Change the SecretKey to a strong, unique value (minimum 32 characters)
- Keep this file locally only for development

### Production Best Practices

For production environments, use one of these approaches:

#### Option 1: User Secrets (Local Development Only - Recommended for Development)

Use Visual Studio's built-in Secret Manager:

```bash
# Open Project User Secrets
# Right-click project → Manage User Secrets

# Or via CLI
dotnet user-secrets init
dotnet user-secrets set "Jwt:SecretKey" "your-production-secret-key-min-32-chars"
dotnet user-secrets set "Jwt:Issuer" "EventBoardApi"
dotnet user-secrets set "Jwt:Audience" "EventBoardClient"
dotnet user-secrets set "Jwt:ExpirationMinutes" "60"
```

Secrets are stored in:
```
Windows: %APPDATA%\Microsoft\UserSecrets\<user-secrets-id>\secrets.json
macOS: ~/.microsoft/usersecrets/<user-secrets-id>/secrets.json
Linux: ~/.microsoft/usersecrets/<user-secrets-id>/secrets.json
```

#### Option 2: Environment Variables (Recommended for Production/Deployment)

Set environment variables on your server:

```bash
# Linux/macOS
export Jwt__SecretKey="your-production-secret-key-min-32-chars"
export Jwt__Issuer="EventBoardApi"
export Jwt__Audience="EventBoardClient"
export Jwt__ExpirationMinutes="60"

# Windows (Command Prompt)
setx Jwt:SecretKey "your-production-secret-key-min-32-chars"
setx Jwt:Issuer "EventBoardApi"
setx Jwt:Audience "EventBoardClient"
setx Jwt:ExpirationMinutes "60"

# Windows (PowerShell)
$env:Jwt__SecretKey = "your-production-secret-key-min-32-chars"
$env:Jwt__Issuer = "EventBoardApi"
$env:Jwt__Audience = "EventBoardClient"
$env:Jwt__ExpirationMinutes = "60"
```

#### Option 3: Azure Key Vault (Enterprise)

For Azure deployments:

```csharp
// In Program.cs
var keyVaultUrl = new Uri(builder.Configuration["KeyVault:Url"]);
builder.Configuration.AddAzureKeyVault(
	keyVaultUrl,
	new DefaultAzureCredential());
```

## JWT Token Structure

The generated JWT contains the following claims:

| Claim | Type | Example |
|-------|------|---------|
| `NameIdentifier` | User ID | `550e8400-e29b-41d4-a716-446655440000` |
| `Email` | Email | `user@example.com` |
| `Role` | Role | `User` or `Admin` |
| `sub` | Subject (JWT standard) | `550e8400-e29b-41d4-a716-446655440000` |
| `exp` | Expiration (Unix timestamp) | `1720345678` |
| `iss` | Issuer | `EventBoardApi` |
| `aud` | Audience | `EventBoardClient` |

## Usage

### Generating a Token

```csharp
var token = _jwtTokenService.GenerateToken(user);
```

### Authentication Flow

1. **Register**: User provides email/password → New user created → JWT token returned
   ```
   POST /api/auth/register
   {
	 "email": "user@example.com",
	 "password": "SecurePassword123"
   }
   ```

2. **Login**: User provides email/password → Password verified → JWT token returned
   ```
   POST /api/auth/login
   {
	 "email": "user@example.com",
	 "password": "SecurePassword123"
   }
   ```

### Using the Token

Include the token in the `Authorization` header:

```
Authorization: Bearer eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...
```

## Implementation Details

### JwtTokenService

- **Algorithm**: HS256 (HMAC with SHA-256)
- **Expiration**: 1 hour (configurable via appsettings)
- **Signing Method**: SymmetricSecurityKey
- **Libraries Used**:
  - `System.IdentityModel.Tokens.Jwt`
  - `Microsoft.IdentityModel.Tokens`

### Security Features

✅ **Password Hashing**: BCrypt with salt
✅ **Token Signing**: HS256 with secret key
✅ **Token Expiration**: 1-hour default expiration
✅ **Claim-based Authorization**: User role included in token
✅ **Secret Management**: Externalized configuration

## Next Steps

1. **Add JWT Authentication Middleware** (optional):
   ```csharp
   // In Program.cs
   builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	   .AddJwtBearer(options =>
	   {
		   options.TokenValidationParameters = new TokenValidationParameters
		   {
			   ValidateIssuer = true,
			   ValidIssuer = builder.Configuration["Jwt:Issuer"],
			   ValidateAudience = true,
			   ValidAudience = builder.Configuration["Jwt:Audience"],
			   ValidateIssuerSigningKey = true,
			   IssuerSigningKey = new SymmetricSecurityKey(
				   Encoding.UTF8.GetBytes(builder.Configuration["Jwt:SecretKey"]))
		   };
	   });

   app.UseAuthentication();
   ```

2. **Add Authorization Attributes to Controllers**:
   ```csharp
   [Authorize]
   public async Task<IActionResult> GetUserProfile()
   {
	   var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
	   // ...
   }

   [Authorize(Roles = "Admin")]
   public async Task<IActionResult> GetAllUsers()
   {
	   // ...
   }
   ```

## File Structure

```
Services/
├── IAuthService.cs          # Auth interface with DTOs
├── AuthService.cs           # Auth implementation with BCrypt
├── JwtTokenService.cs       # JWT token generation
└── IJwtTokenService.cs      # (included in JwtTokenService.cs)

appsettings.Development.json  # JWT config (not committed)
.gitignore                    # Excludes sensitive files
```

## Troubleshooting

### "JWT secret key is not configured"
- Ensure `Jwt:SecretKey` is set in appsettings.Development.json or environment variables
- Check the configuration key name uses colons: `Jwt:SecretKey`

### Token Validation Failed
- Verify the secret key matches between token generation and validation
- Check token expiration time hasn't passed
- Ensure issuer and audience match configuration

### User Secrets Not Working
- Run `dotnet user-secrets init` in the project directory
- Verify `UserSecretsId` is set in .csproj file

## References

- [Microsoft JWT Documentation](https://learn.microsoft.com/en-us/dotnet/api/system.identitymodel.tokens.jwt)
- [User Secrets in .NET](https://learn.microsoft.com/en-us/aspnet/core/security/app-secrets)
- [JWT Best Practices](https://tools.ietf.org/html/rfc8725)
