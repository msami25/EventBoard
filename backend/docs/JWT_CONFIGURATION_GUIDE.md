# JWT Configuration Guide: Symmetric vs. Asymmetric Keys

## Overview

This document explains the JWT configuration for the EventBoard API and provides guidance on transitioning from symmetric (HS256) to asymmetric (RS256) keys for production.

---

## Current Configuration (Development - HS256 Symmetric)

### Why Symmetric for Development?

- **Simplicity**: Single secret key is easier to manage in local development
- **Performance**: Minimal overhead for testing and development cycles
- **Configuration**: Store in `appsettings.Development.json` (excluded from source control via `.gitignore`)

### Symmetric Key Setup (Current)

```json
// appsettings.Development.json
{
  "Jwt": {
	"SecretKey": "your-super-secret-key-min-32-characters-long-change-this!!!",
	"Issuer": "EventBoardApi",
	"Audience": "EventBoardClient",
	"AccessTokenMinutes": 15,
	"RefreshTokenDays": 7
  }
}
```

**Algorithm**: HS256 (HMAC SHA-256)
- Used for both **signing** and **validating** tokens
- Same secret required on server side

---

## Production Configuration (RSA Asymmetric)

### Why Asymmetric for Production?

1. **Security Isolation**: Private key never shared; public key distributed to token validators
2. **Multi-Service Architecture**: Multiple services can validate tokens using the public key without knowing the private key
3. **Key Rotation**: Easier to rotate keys without affecting all services
4. **Token Validation**: Third-party services can validate your tokens

### RSA Key Generation

Generate RSA key pair (typically 2048 or 4096 bits):

```bash
# Generate private key
openssl genrsa -out private.pem 2048

# Extract public key
openssl rsa -in private.pem -pubout -out public.pem
```

### ASP.NET Core Implementation (RS256)

#### 1. Load RSA Keys from Files or Secrets

```csharp
// Program.cs - Load RSA keys for production
var builder = WebApplication.CreateBuilder(args);

if (builder.Environment.IsProduction())
{
	// Load RSA keys from secure storage (Azure Key Vault, etc.)
	var privateKeyPem = await LoadPrivateKeyAsync(); // From secrets manager
	var rsa = RSA.Create();
	rsa.ImportFromPem(privateKeyPem.ToCharArray());

	var signingKey = new RsaSecurityKey(rsa);

	builder.Services.AddScoped<IJwtTokenService>(sp =>
		new JwtTokenServiceRsa(builder.Configuration, sp.GetRequiredService<ILogger<JwtTokenService>>(), signingKey)
	);
}
```

#### 2. Update JwtTokenService for RSA

```csharp
public class JwtTokenServiceRsa : IJwtTokenService
{
	private readonly RsaSecurityKey _signingKey;
	private readonly IConfiguration _configuration;
	private readonly ILogger<JwtTokenService> _logger;

	public JwtTokenServiceRsa(IConfiguration configuration, ILogger<JwtTokenService> logger, RsaSecurityKey signingKey)
	{
		_configuration = configuration;
		_logger = logger;
		_signingKey = signingKey;
	}

	public string GenerateAccessToken(User user)
	{
		var credentials = new SigningCredentials(_signingKey, SecurityAlgorithms.RsaSha256);

		var claims = new[]
		{
			new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
			new Claim(ClaimTypes.Email, user.Email),
			new Claim(ClaimTypes.Role, user.Role),
			new Claim("sub", user.Id.ToString()),
			new Claim("type", "access")
		};

		var tokenDescriptor = new SecurityTokenDescriptor
		{
			Subject = new ClaimsIdentity(claims),
			Expires = DateTime.UtcNow.AddMinutes(15),
			Issuer = _configuration["Jwt:Issuer"],
			Audience = _configuration["Jwt:Audience"],
			SigningCredentials = credentials
		};

		var tokenHandler = new JwtSecurityTokenHandler();
		var token = tokenHandler.CreateToken(tokenDescriptor);
		return tokenHandler.WriteToken(token);
	}

	public string GenerateRefreshToken()
	{
		// Same as before - refresh tokens don't use signing
		var randomBytes = new byte[64];
		using (var rng = RandomNumberGenerator.Create())
		{
			rng.GetBytes(randomBytes);
		}
		return Convert.ToBase64String(randomBytes)
			.Replace("+", "-")
			.Replace("/", "_")
			.TrimEnd('=');
	}
}
```

#### 3. Update JWT Bearer Configuration for RSA Validation

```csharp
// For validation, load the public key
var publicKeyPem = await LoadPublicKeyAsync(); // From your API or secrets
var rsa = RSA.Create();
rsa.ImportFromPem(publicKeyPem.ToCharArray());
var validationKey = new RsaSecurityKey(rsa);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.TokenValidationParameters = new TokenValidationParameters
		{
			ValidateIssuer = true,
			ValidIssuer = builder.Configuration["Jwt:Issuer"],
			ValidateAudience = true,
			ValidAudience = builder.Configuration["Jwt:Audience"],
			ValidateLifetime = true,
			ValidateIssuerSigningKey = true,
			IssuerSigningKey = validationKey // RSA public key
		};
	});
```

---

## Token Lifetime Configuration

| Token Type | Lifetime | Purpose |
|-----------|----------|---------|
| **Access Token** | 15 minutes | Short-lived; used for API requests |
| **Refresh Token** | 7 days | Long-lived; used to obtain new access tokens |

### Why Short Access Tokens?

- **Security**: Limits impact of token compromise
- **Revocation**: Faster invalidation in blacklist
- **Stateless Auth**: Client automatically refreshes before expiration

### Refresh Token Flow

1. Client receives `AccessToken` (15 min) + `RefreshToken` (7 days) via httpOnly cookie on login
2. Client uses `AccessToken` for API requests
3. When `AccessToken` expires (after 15 min), client calls `/api/auth/refresh`
4. Server validates `RefreshToken` from cookie and issues new `AccessToken` + new `RefreshToken` (rotation)
5. Old `RefreshToken` is revoked

---

## Best Practices

### Storage

| Storage Type | Token | Security | Use Case |
|-------------|-------|----------|----------|
| **HttpOnly Cookie** | Refresh | ✅ Immune to XSS | Production (current) |
| **Session Storage** | Refresh | ❌ Vulnerable to XSS | Avoid in production |
| **Local Storage** | Refresh | ❌ Vulnerable to XSS | Avoid in production |
| **Memory Variable** | Access | ✅ Short-lived, in-memory | Recommended |

### Cookie Security Attributes

```csharp
Response.Cookies.Append("refreshToken", token, new CookieOptions
{
	HttpOnly = true,      // Prevent JavaScript access (XSS protection)
	Secure = true,        // HTTPS only
	SameSite = SameSiteMode.Strict,  // CSRF protection
	Expires = DateTime.UtcNow.AddDays(7)
});
```

### Token Blacklisting

- **On Logout**: Add access token to blacklist
- **On Refresh**: Revoke old refresh token in database
- **Cleanup**: In-memory blacklist auto-cleans expired tokens every hour

---

## Migration Checklist: Development → Production

- [ ] Generate RSA key pair (2048 or 4096 bits)
- [ ] Store private key in Azure Key Vault (or equivalent secrets manager)
- [ ] Store public key in a safe, accessible location (API endpoint or config)
- [ ] Create `JwtTokenServiceRsa` implementation
- [ ] Update `Program.cs` for RSA key loading in production
- [ ] Update JWT Bearer token validation to use RSA public key
- [ ] Implement key rotation strategy (e.g., quarterly)
- [ ] Enable HTTPS enforcement in production
- [ ] Set `Secure = true` on all cookies
- [ ] Test token refresh flow
- [ ] Monitor token blacklist size and cleanup frequency

---

## Testing

### Local Testing with Symmetric Keys (Current)

```bash
# Register user
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"Password123!"}'

# Response includes AccessToken (JWT) and RefreshToken (httpOnly cookie)

# Use AccessToken for API requests
curl -X GET http://localhost:5000/api/events \
  -H "Authorization: Bearer <AccessToken>"

# Refresh tokens after 15 minutes
curl -X POST http://localhost:5000/api/auth/refresh

# Logout (blacklist access token)
curl -X POST http://localhost:5000/api/auth/logout \
  -H "Authorization: Bearer <AccessToken>"
```

### Production Testing with RSA Keys

Same endpoints, but tokens are signed with RSA private key and validated with public key.

---

## Security Recommendations

1. **Never commit secrets** to source control (`.gitignore` already configured)
2. **Rotate RSA keys** on a schedule (e.g., annually or per compliance requirement)
3. **Monitor token blacklist** size to prevent memory leaks
4. **Use HTTPS always** in production
5. **Implement rate limiting** on auth endpoints to prevent brute force
6. **Log authentication events** for audit trails
7. **Validate CORS origins** (currently restricted to `http://localhost:5173` for React dev)

---

## References

- [Microsoft: JWT Bearer Authentication](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.authentication.jwtbearer)
- [RFC 7519: JSON Web Token (JWT)](https://tools.ietf.org/html/rfc7519)
- [OWASP: Token Storage Best Practices](https://owasp.org/www-community/attacks/xss/)
- [OpenSSL RSA Key Generation](https://www.ssl.com/article/working-with-rsa-keys/)
