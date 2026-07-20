# EventBoard API Documentation

> **Historical documentation:** This folder predates the gated implementation phases and includes stale examples and production-readiness language. Use the repository [README](../../README.md), [acceptance matrix](../../ACCEPTANCE-MATRIX.md), and current controller source for authoritative setup and behavior.

## Quick Start

Welcome to the EventBoard API documentation. This folder contains comprehensive guides for the JWT authentication system and API usage.

### 📋 Documentation Files

#### 1. **FINAL_STATUS.md** ← **START HERE**
The current status and summary of the complete JWT authentication implementation.
- Build status: ✅ Successful
- Implementation checklist
- Security features overview
- Quick testing guide

#### 2. **API_ENDPOINTS_REFERENCE.md**
Complete reference for all API endpoints with:
- Endpoint URLs and methods
- Request/response examples
- Error codes and messages
- cURL command examples
- Authentication requirements

#### 3. **IMPLEMENTATION_SUMMARY.md**
Detailed implementation guide including:
- Architecture overview
- Features implemented
- Configuration details
- Security measures
- Production deployment checklist
- File changes summary

#### 4. **JWT_CONFIGURATION_GUIDE.md**
Configuration and setup guide covering:
- Development setup (HS256 symmetric)
- Production setup (RS256 asymmetric)
- Token lifetime configuration
- Best practices for keys
- Migration checklist

#### 5. **JWT_REFRESH_PATTERN_COMPARISON.md**
Standards compliance documentation:
- RFC 6749 (OAuth 2.0) compliance
- RFC 7519 (JWT) compliance
- OWASP recommendations
- Security comparison matrix
- Testing scenarios

#### 6. **COMPLETION_SUMMARY.md**
Final checklist and summary:
- All completed tasks
- Architecture diagram
- Verification checklist
- Production deployment steps
- Project statistics

---

## 🚀 Getting Started

### 1. Register a User
```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"SecurePass123!"}'
```

**Response includes:**
- `accessToken` (JWT, 15 min lifetime)
- `refreshToken` (HttpOnly cookie, 7 days)
- User info

### 2. Call Protected Endpoints
```bash
curl -X GET http://localhost:5000/api/events \
  -H "Authorization: Bearer <accessToken>"
```

### 3. Refresh After 15 Minutes
```bash
curl -X POST http://localhost:5000/api/auth/refresh
```
Browser automatically sends refreshToken cookie

### 4. Logout
```bash
curl -X POST http://localhost:5000/api/auth/logout \
  -H "Authorization: Bearer <accessToken>"
```

---

## 🔐 Security Features

✅ **Authentication**
- JWT-based (HS256 for dev, RS256 for prod)
- Secure refresh token storage (HttpOnly cookies)
- Token validation on every request

✅ **Authorization**
- Role-based access control (User, Admin)
- Admin-only endpoints protected

✅ **Token Management**
- Short-lived access tokens (15 minutes)
- Long-lived refresh tokens (7 days)
- Token rotation on refresh
- Token blacklisting on logout

✅ **Protection Against**
- XSS attacks (HttpOnly cookies)
- CSRF attacks (SameSite=Strict)
- Token theft (short-lived tokens)
- Token reuse (blacklisting, revocation)
- SQL injection (EF Core parameterized queries)
- Weak passwords (min 8 characters, BCrypt hashing)

---

## 📊 Token Lifecycle

```
┌─────────────────────┐
│   Register/Login    │
└─────────┬───────────┘
		  │
	┌─────▼─────┐
	│  Tokens   │
	│ Issued    │
	└─────┬─────┘
		  │
	┌─────▼──────────────────┐
	│ AccessToken (15 min)   │ ← Use for API calls
	│ RefreshToken (7 days)  │ ← Stored in HttpOnly cookie
	└─────┬──────────────────┘
		  │
	┌─────▼─────────────┐
	│ Make API Requests │
	└─────┬─────────────┘
		  │
	┌─────▼───────────────────────┐
	│ After 15 minutes:           │
	│ AccessToken Expires         │
	└─────┬───────────────────────┘
		  │
	┌─────▼──────────────────┐
	│ POST /api/auth/refresh │ ← New access token issued
	│ (RefreshToken auto)    │ ← New refresh token issued (old revoked)
	└─────┬──────────────────┘
		  │
	┌─────▼─────────────┐
	│ Back to API Calls │
	└─────┬─────────────┘
		  │
	┌─────▼────────────┐
	│ POST /api/logout │ ← Token blacklisted & cookie deleted
	└────────────────┘
```

---

## 🛠️ Development

### Prerequisites
- .NET 8.0 SDK
- SQL Server LocalDB
- Visual Studio 2026 (or VS Code)

### Configuration
Edit `appsettings.Development.json`:
```json
{
  "Jwt": {
	"SecretKey": "your-super-secret-key-min-32-characters-long",
	"Issuer": "EventBoardApi",
	"Audience": "EventBoardClient",
	"AccessTokenMinutes": 15,
	"RefreshTokenDays": 7
  }
}
```

### Build & Run
```bash
cd EventBoard.Api
dotnet build
dotnet run
```

Server runs on `http://localhost:5000` (HTTP) or `https://localhost:5001` (HTTPS)

---

## 📦 Production Deployment

### Before Deployment
- [ ] Generate RSA key pair (2048+ bits)
- [ ] Store keys in secrets manager (Azure Key Vault, AWS Secrets Manager)
- [ ] Update CORS allowed origins (remove localhost)
- [ ] Enable HTTPS enforcement
- [ ] Run database migrations
- [ ] Implement rate limiting
- [ ] Set up logging/monitoring

### Key Steps
1. See `JWT_CONFIGURATION_GUIDE.md` for RSA setup
2. Follow `IMPLEMENTATION_SUMMARY.md` production checklist
3. Test all endpoints with production configuration
4. Monitor token usage and blacklist size

---

## 🧪 Testing

### Manual Testing
Use cURL, Postman, or Insomnia with examples in:
- `API_ENDPOINTS_REFERENCE.md` (cURL examples)
- `JWT_REFRESH_PATTERN_COMPARISON.md` (test scenarios)

### Automated Testing
Create integration tests for:
- Registration flow
- Token refresh cycle
- Logout and blacklisting
- Role-based authorization
- Error handling

---

## 🔍 Architecture

### Components

**Controllers**
- `AuthController` - Auth endpoints (register, login, refresh, logout)
- `EventsController` - Event CRUD (role-protected)
- `UsersController` - User CRUD

**Services**
- `AuthService` - Authentication logic
- `JwtTokenService` - Token generation
- `ITokenBlacklist` - Token revocation

**Repositories**
- `UserRepository` - User data access
- `RefreshTokenRepository` - Refresh token persistence

**Models**
- `User` - User entity (Id, Email, PasswordHash, Role)
- `RefreshToken` - Refresh token entity (tracking, revocation)
- `Event` - Event entity (linked to User)

---

## 📚 Standards & Compliance

### Standards
- ✅ RFC 6749 - OAuth 2.0 Authorization Framework
- ✅ RFC 7519 - JSON Web Token (JWT)
- ✅ OWASP - Application Security

### Security Standards
- OWASP Authentication Cheat Sheet
- OWASP Token Storage Best Practices
- Microsoft Identity Security Guidelines

---

## 🚨 Common Issues & Solutions

### Issue: Build Fails with JWT Bearer Error
**Solution:** Ensure `Microsoft.AspNetCore.Authentication.JwtBearer` NuGet package is installed

### Issue: Refresh Token Expires Immediately
**Solution:** Check `appsettings.Development.json` for correct expiration settings

### Issue: CORS Error When Calling API
**Solution:** Ensure browser origin matches `AllowOrigins` and credentials are enabled

### Issue: 401 Unauthorized After 15 Minutes
**Solution:** Normal behavior - call `/api/auth/refresh` to get new access token

### Issue: Logout Doesn't Work
**Solution:** Ensure token is passed in `Authorization: Bearer` header

---

## 📞 Support

### Documentation
- Implementation details: `IMPLEMENTATION_SUMMARY.md`
- API usage: `API_ENDPOINTS_REFERENCE.md`
- Configuration: `JWT_CONFIGURATION_GUIDE.md`
- Compliance: `JWT_REFRESH_PATTERN_COMPARISON.md`

### Code Comments
Each service and controller includes detailed comments explaining logic and security considerations.

### Logging
Enable detailed logging in `appsettings.Development.json`:
```json
{
  "Logging": {
	"LogLevel": {
	  "Default": "Information",
	  "Microsoft.AspNetCore": "Warning"
	}
  }
}
```

---

## 📈 Monitoring & Metrics

Track in production:
- Token refresh frequency
- Failed login attempts
- Logout events
- Token blacklist size
- Exception rates

---

## 📝 License & Attribution

This implementation follows industry best practices and RFC standards for JWT and OAuth 2.0.

---

**Last Updated:** January 2024
**Status:** Production Ready ✅
**Build:** Successful
**Errors:** 0
**Warnings:** 0
