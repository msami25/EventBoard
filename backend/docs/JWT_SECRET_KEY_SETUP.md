# Quick JWT Secret Key Setup

## ⚠️ Important Security Notice

**NEVER commit `appsettings.Development.json` to source control!**
This file is already in `.gitignore` for your protection.

## Generate a Strong Secret Key

Use one of these methods to generate a secure secret key (minimum 32 characters):

### Option 1: PowerShell
```powershell
[Convert]::ToBase64String((1..32 | ForEach-Object { [byte](Get-Random -Max 256) }))
```

### Option 2: OpenSSL
```bash
openssl rand -base64 32
```

### Option 3: .NET CLI
```csharp
System.Convert.ToBase64String(System.Security.Cryptography.RandomNumberGenerator.GetBytes(32))
```

### Option 4: Online Generator
Visit: https://generate.cryptoformatts.com/base64

## Update Your Local Configuration

### For Local Development (appsettings.Development.json)

```json
{
  "Jwt": {
	"SecretKey": "YOUR_GENERATED_SECRET_KEY_HERE",
	"Issuer": "EventBoardApi",
	"Audience": "EventBoardClient",
	"ExpirationMinutes": 60
  }
}
```

Replace `YOUR_GENERATED_SECRET_KEY_HERE` with your generated key.

### For Production (Use User Secrets or Environment Variables)

**Option A: Visual Studio User Secrets**

1. Right-click project → **Manage User Secrets**
2. Add to `secrets.json`:
```json
{
  "Jwt:SecretKey": "YOUR_PRODUCTION_SECRET_KEY_HERE",
  "Jwt:Issuer": "EventBoardApi",
  "Jwt:Audience": "EventBoardClient",
  "Jwt:ExpirationMinutes": "60"
}
```

**Option B: CLI**
```bash
dotnet user-secrets init
dotnet user-secrets set "Jwt:SecretKey" "YOUR_PRODUCTION_SECRET_KEY_HERE"
```

**Option C: Environment Variables**
```bash
# PowerShell
$env:Jwt__SecretKey = "YOUR_PRODUCTION_SECRET_KEY_HERE"

# Command Prompt
setx Jwt:SecretKey "YOUR_PRODUCTION_SECRET_KEY_HERE"

# Linux/macOS
export Jwt__SecretKey="YOUR_PRODUCTION_SECRET_KEY_HERE"
```

## Test Your Setup

After configuration, run:
```bash
dotnet run
```

Your API should start without JWT configuration errors. You can now test the endpoints:

```bash
# Register
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"Password123!"}'

# Login
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"Password123!"}'
```

You should receive a JWT token in the response!

## File Status

- ✅ `appsettings.Development.json` - Local secrets (in .gitignore)
- ✅ `Services/JwtTokenService.cs` - Token generation service
- ✅ `Services/AuthService.cs` - Updated with token generation
- ✅ `Program.cs` - Services registered
- ✅ `.gitignore` - Development config excluded from git

## Troubleshooting

### Error: "JWT secret key is not configured"
- ✓ Check `appsettings.Development.json` exists and has valid JSON
- ✓ Verify `Jwt:SecretKey` is set and not empty
- ✓ Ensure file is not corrupted (open with text editor)

### Error: "Invalid configuration key"
- ✓ Use colons (`:`) for nested keys: `Jwt:SecretKey`
- ✓ Don't use underscores in appsettings.json files
- ✓ Environment variables use underscores: `Jwt__SecretKey`
