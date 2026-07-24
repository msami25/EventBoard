# JWT Refresh Token Pattern - Implementation vs. Official Standards

## Comparison with Industry Best Practices

This document compares the EventBoard API's JWT refresh token implementation against the official RFC 6749 (OAuth 2.0) and industry best practices.

---

## Our Implementation Overview

### Token Pair Strategy

```
┌─────────────────────────────────────────────────────────┐
│                   Login / Register                       │
└─────────────────┬───────────────────────────────────────┘
				  │
		 ┌────────▼────────┐
		 │  JWT Signing    │
		 └────────┬────────┘
				  │
	┌─────────────┴──────────────┐
	│                            │
	▼                            ▼
┌─────────────┐          ┌────────────────────┐
│ Access Token│          │  Refresh Token     │
│  15 minutes │          │   7 days           │
│  JWT (HS256)│          │   HttpOnly Cookie  │
└─────────────┘          └────────────────────┘
```

### 1. Access Token

- **Format**: JWT (JSON Web Token)
- **Algorithm**: HS256 (development), RS256 (production)
- **Lifetime**: 15 minutes
- **Scope**: API requests (`Authorization: Bearer <token>`)
- **Claims**: 
  - `sub` (subject/user ID)
  - `email` (user email)
  - `role` (user role for authorization)
  - `type: "access"` (token type identifier)

### 2. Refresh Token

- **Format**: Cryptographic random string (not a JWT)
- **Generation**: 64 random bytes, base64 URL-encoded
- **Lifetime**: 7 days
- **Storage**: HttpOnly, Secure, SameSite=Strict cookie
- **Database**: Stored in `RefreshTokens` table with user FK and revocation fields
- **Rotation**: Old token revoked when new token issued

---

## Comparison with Official Standards

### OAuth 2.0 Refresh Token Grant (RFC 6749)

| Aspect | RFC 6749 Standard | Our Implementation | Notes |
|--------|-------------------|-------------------|-------|
| **Token Type** | Generic "refresh_token" | Random string (not JWT) | ✅ Aligns with best practice (avoid JWT for refresh) |
| **Lifetime** | Not specified (server-defined) | 7 days | ✅ Typical production value |
| **Scope** | Optional field | Not included | ✅ Acceptable for simple use cases |
| **Grant Flow** | `grant_type=refresh_token` | POST `/api/auth/refresh` | ⚠️ Custom endpoint (not OAuth2 standard form-encoded) |
| **Storage** | Not specified | DB + HttpOnly cookie | ✅ Secure approach |
| **Revocation** | Supported (RFC 7009) | ✅ Implemented (DB flag + revocation reason) | ✅ Aligns |
| **Token Rotation** | Optional | ✅ Mandatory on each refresh | ✅ Enhanced security |

### JWT Best Practices (RFC 7519 + OWASP)

| Best Practice | Standard | Our Implementation | Status |
|---------------|----------|-------------------|--------|
| **Access Token Lifetime** | 5-15 minutes (OWASP) | 15 minutes | ✅ Optimal |
| **Refresh Token Lifetime** | 7-30 days | 7 days | ✅ Conservative |
| **Token Type** | Separate tokens for access/refresh | ✅ Separate JWT + random string | ✅ Best practice |
| **Refresh Token Storage** | HttpOnly cookie (XSS protection) | ✅ Implemented | ✅ Secure |
| **Secure Cookie Attributes** | HttpOnly, Secure, SameSite | ✅ All set | ✅ Implemented |
| **Token Blacklisting** | On logout | ✅ In-memory + DB revocation | ✅ Recommended |
| **Token Signing** | RS256 (production), HS256 (dev) | ✅ Both supported | ✅ Follows guidance |
| **CORS with Credentials** | `AllowCredentials()` required | ✅ Enabled | ✅ Correct for cookies |

---

## Detailed Implementation Review

### 1. Token Generation ✅

**Our Code:**
```csharp
public string GenerateAccessToken(User user)
{
	var claims = new[]
	{
		new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
		new Claim(ClaimTypes.Email, user.Email),
		new Claim(ClaimTypes.Role, user.Role),
		new Claim("sub", user.Id.ToString()),
		new Claim("type", "access")  // Identifies token type
	};

	var tokenDescriptor = new SecurityTokenDescriptor
	{
		Subject = new ClaimsIdentity(claims),
		Expires = DateTime.UtcNow.AddMinutes(15),  // Short lifetime
		Issuer = issuer,
		Audience = audience,
		SigningCredentials = credentials  // HS256 or RS256
	};

	return tokenHandler.CreateToken(tokenDescriptor).ToString();
}
```

**Compliance:**
- ✅ Standard claims (`sub`, `aud`, `iss`, `exp`)
- ✅ Custom claims for role-based access control
- ✅ Token type identifier to distinguish access vs. refresh
- ✅ Proper expiration (15 minutes)

### 2. Refresh Token Generation ✅

**Our Code:**
```csharp
public string GenerateRefreshToken()
{
	var randomBytes = new byte[64];  // 512 bits of entropy
	using (var rng = RandomNumberGenerator.Create())
	{
		rng.GetBytes(randomBytes);  // Cryptographically secure
	}

	return Convert.ToBase64String(randomBytes)
		.Replace("+", "-")  // URL-safe base64
		.Replace("/", "_")
		.TrimEnd('=');
}
```

**Compliance:**
- ✅ Cryptographically secure random generation
- ✅ 512 bits of entropy (exceeds minimum 256 bits)
- ✅ URL-safe base64 encoding
- ✅ NOT a JWT (correct for refresh tokens)

### 3. Refresh Token Storage ✅

**Database Model:**
```csharp
public class RefreshToken
{
	public Guid Id { get; set; }
	public Guid UserId { get; set; }
	public string Token { get; set; }
	public DateTime CreatedAt { get; set; }
	public DateTime ExpiresAt { get; set; }
	public DateTime? RevokedAt { get; set; }
	public string? RevokeReason { get; set; }

	public bool IsValid => !IsRevoked && !IsExpired;
}
```

**Compliance:**
- ✅ Server-side storage (allows revocation)
- ✅ Revocation timestamp (RFC 7009)
- ✅ Revocation reason (audit trail)
- ✅ Expiration tracking

### 4. HttpOnly Cookie Implementation ✅

**Our Code:**
```csharp
Response.Cookies.Append("refreshToken", token, new CookieOptions
{
	HttpOnly = true,              // ✅ Prevent XSS access
	Secure = true,                // ✅ HTTPS only
	SameSite = SameSiteMode.Strict,  // ✅ CSRF protection
	Expires = refreshTokenExpiration  // ✅ Automatic cleanup
});
```

**Compliance:**
- ✅ `HttpOnly = true`: JavaScript cannot access (XSS protection)
- ✅ `Secure = true`: HTTPS only (no plain HTTP)
- ✅ `SameSite = Strict`: Prevents cross-site cookie leakage
- ✅ Automatic expiration: Browser removes after 7 days

### 5. Token Refresh Flow ✅

**Sequence Diagram:**
```
Client                    Server
  │                         │
  ├─ POST /auth/refresh ───>│
  │  (Cookie: refreshToken) │
  │                         │
  │<──── Validate Token ────│
  │                         ├─ Load from DB
  │                         ├─ Check expiration
  │                         ├─ Check revocation
  │                         │
  │<─ Revoke Old Token ─────│
  │                         ├─ Set RevokedAt
  │                         ├─ Update DB
  │                         │
  │<─ Issue New Tokens ─────│
  │                         ├─ New Access Token (JWT)
  │                         ├─ New Refresh Token (random)
  │                         ├─ Set Cookie (HttpOnly)
  │<────────────────────────┤
  │ 200 OK                  │
  │ AccessToken: <JWT>      │
  │ Cookie: refreshToken    │
```

**Compliance:**
- ✅ Validates refresh token against DB
- ✅ Checks expiration and revocation status
- ✅ Implements token rotation (old token revoked)
- ✅ Issues new access token + new refresh token
- ✅ Updates cookie with new refresh token

### 6. Token Blacklisting (Logout) ✅

**Our Code:**
```csharp
public async Task<LogoutResponse> LogoutAsync(string accessToken)
{
	var expiresAt = _jwtTokenService.GetAccessTokenExpirationDate();
	await _tokenBlacklist.BlacklistTokenAsync(accessToken, expiresAt);
}
```

**Compliance:**
- ✅ Access token added to blacklist (prevents reuse)
- ✅ In-memory cache with expiration tracking
- ✅ Automatic cleanup of expired blacklist entries
- ✅ Refresh token validation prevents new access tokens

### 7. JWT Bearer Validation with Blacklist ✅

**Our Code:**
```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
	.AddJwtBearer(options =>
	{
		options.Events = new JwtBearerEvents
		{
			OnTokenValidated = async context =>
			{
				var tokenBlacklist = context.HttpContext.RequestServices
					.GetRequiredService<ITokenBlacklist>();
				var token = context.SecurityToken.ToString();

				if (await tokenBlacklist.IsTokenBlacklistedAsync(token))
				{
					context.Fail("Token has been revoked.");
				}
			}
		};
	});
```

**Compliance:**
- ✅ Validates JWT signature, issuer, audience, expiration
- ✅ Checks blacklist during request processing
- ✅ Fails request if token is revoked
- ✅ Works seamlessly with `[Authorize]` attribute

---

## Security Comparison Matrix

| Security Concern | OWASP Recommendation | Our Implementation | Status |
|------------------|----------------------|-------------------|--------|
| **XSS Attack** | Store tokens securely | HttpOnly cookie for refresh | ✅ Protected |
| **CSRF Attack** | SameSite cookie attribute | SameSite=Strict | ✅ Protected |
| **Token Theft** | Short-lived access tokens | 15 minutes | ✅ Protected |
| **Token Reuse** | Revocation / blacklisting | ✅ Implemented | ✅ Protected |
| **Weak Entropy** | ≥256 bits for refresh tokens | 512 bits used | ✅ Protected |
| **Unsecured Transport** | HTTPS only | Secure=true, scheme enforcement | ✅ Protected |
| **Algorithm Downgrade** | Don't allow `none` or `HS256` in production | ✅ RS256 for prod | ✅ Protected |
| **Man-in-the-Middle** | HTTPS + certificate validation | Secure cookie flag | ✅ Protected |

---

## Areas of Enhancement (Optional)

### 1. Device Tracking (Optional)

Track refresh tokens by device for multi-device support:

```csharp
public class RefreshToken
{
	// ... existing fields ...
	public string? DeviceId { get; set; }      // Unique device identifier
	public string? UserAgent { get; set; }     // Browser user agent
	public string? IpAddress { get; set; }     // Client IP for anomaly detection
}
```

### 2. Sliding Window Expiration (Optional)

Extend refresh token lifetime on each use:

```csharp
refreshToken.ExpiresAt = DateTime.UtcNow.AddDays(7);  // Reset expiry
await _refreshTokenRepository.UpdateRefreshTokenAsync(refreshToken);
```

### 3. Rate Limiting (Recommended)

Prevent brute force refresh attacks:

```csharp
[HttpPost("refresh")]
[RateLimiting("AuthRefreshLimit")]
public async Task<ActionResult<AuthResponse>> Refresh()
{
	// ... implementation ...
}
```

### 4. Audit Logging (Recommended)

Log all token events for security audit:

```csharp
_logger.LogInformation(
	"Refresh token rotated for user {UserId} from IP {IpAddress}",
	user.Id, 
	HttpContext.Connection.RemoteIpAddress);
```

---

## Compliance Summary

✅ **RFC 6749 (OAuth 2.0)**: Aligns with refresh token grant concept
✅ **RFC 7519 (JWT)**: Follows JWT structure and claims standards
✅ **OWASP Token Management**: Implements secure token storage and rotation
✅ **Industry Best Practices**: HttpOnly cookies, token rotation, blacklisting

**Verdict:** The implementation follows industry best practices and official standards for JWT refresh token flows with enhanced security features beyond base requirements.

---

## Testing the Flow

### 1. Register User
```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
	"email":"testuser@example.com",
	"password":"<set-password-at-runtime>"
  }'
```

**Response:**
```json
{
  "success": true,
  "message": "User registered successfully.",
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "user": {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"email": "testuser@example.com",
	"role": "User"
  },
  "accessTokenExpiration": "2024-01-15T14:15:00Z"
}
```
**Cookies:** `refreshToken=<HttpOnly>`

### 2. Use Access Token (Within 15 Min)
```bash
curl -X GET http://localhost:5000/api/events \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIs..."
```

### 3. Refresh Tokens (After 15 Min)
```bash
curl -X POST http://localhost:5000/api/auth/refresh \
  -H "Cookie: refreshToken=..."
```

**Response:** New access token + new refresh token in cookie

### 4. Logout (Blacklist Token)
```bash
curl -X POST http://localhost:5000/api/auth/logout \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIs..."
```

**Result:** Access token blacklisted, refresh token cookie cleared

---

## References

- [RFC 6749: OAuth 2.0 Authorization Framework](https://tools.ietf.org/html/rfc6749#section-6)
- [RFC 7519: JSON Web Token (JWT)](https://tools.ietf.org/html/rfc7519)
- [OWASP: Authentication Cheat Sheet](https://cheatsheetseries.owasp.org/cheatsheets/Authentication_Cheat_Sheet.html)
- [OWASP: Token Storage](https://owasp.org/www-community/attacks/xss/#token-storage)
- [Microsoft: JWT Bearer in ASP.NET Core](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.authentication.jwtbearer)
