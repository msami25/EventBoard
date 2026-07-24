# EventBoard API - Complete Endpoint Reference

## Authentication Endpoints

### 1. Register User

**Endpoint:** `POST /api/auth/register`

**Description:** Create a new user account and receive authentication tokens

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "<set-password-at-runtime>"
}
```

**Input Validation:**
- Email: Required, valid format, max 254 characters
- Password: Required, minimum 8 characters, maximum 128 characters

**Response (200 OK):**
```json
{
  "success": true,
  "message": "User registered successfully.",
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"email": "user@example.com",
	"role": "User"
  },
  "accessTokenExpiration": "2024-01-15T14:15:00Z"
}
```

**Cookies Set:**
- `refreshToken`: HttpOnly, Secure, SameSite=Strict, expires in 7 days

**Error Response (400 Bad Request):**
```json
{
  "success": false,
  "message": "Email already registered."
}
```

---

### 2. Login

**Endpoint:** `POST /api/auth/login`

**Description:** Authenticate user and receive tokens

**Request Body:**
```json
{
  "email": "user@example.com",
  "password": "<set-password-at-runtime>"
}
```

**Response (200 OK):** Same as registration endpoint

**Error Response (401 Unauthorized):**
```json
{
  "success": false,
  "message": "Invalid email or password."
}
```

---

### 3. Refresh Token

**Endpoint:** `POST /api/auth/refresh`

**Description:** Get a new access token using the refresh token

**Request:**
- Method: POST
- Cookie: `refreshToken=...` (HttpOnly cookie sent automatically by browser)
- No body required

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Tokens refreshed successfully.",
  "accessToken": "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9...",
  "user": {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"email": "user@example.com",
	"role": "User"
  },
  "accessTokenExpiration": "2024-01-15T14:30:00Z"
}
```

**Cookies Updated:**
- `refreshToken`: New token set (old token revoked)

**Error Response (401 Unauthorized):**
```json
{
  "success": false,
  "message": "Invalid or expired refresh token."
}
```

---

### 4. Logout

**Endpoint:** `POST /api/auth/logout`

**Description:** Logout user and revoke tokens

**Request:**
- Method: POST
- Header: `Authorization: Bearer <accessToken>`
- No body required

**Response (200 OK):**
```json
{
  "success": true,
  "message": "Logged out successfully."
}
```

**Side Effects:**
- Access token added to blacklist (15 minute expiry)
- Refresh token cookie deleted
- DB refresh token revoked

**Error Response (401 Unauthorized):**
```json
{
  "success": false,
  "message": "Unauthorized"
}
```

---

## Event Endpoints

### 1. Get All Events

**Endpoint:** `GET /api/events`

**Authentication:** Not required (public endpoint)

**Response (200 OK):**
```json
[
  {
	"id": 1,
	"title": "Tech Conference 2024",
	"description": "Annual tech conference",
	"eventDate": "2024-06-15T09:00:00Z",
	"location": "San Francisco, CA",
	"userId": "550e8400-e29b-41d4-a716-446655440000"
  }
]
```

---

### 2. Get Event by ID

**Endpoint:** `GET /api/events/{id}`

**Parameters:**
- `id` (path): Event ID (integer)

**Authentication:** Not required

**Response (200 OK):**
```json
{
  "id": 1,
  "title": "Tech Conference 2024",
  "description": "Annual tech conference",
  "eventDate": "2024-06-15T09:00:00Z",
  "location": "San Francisco, CA",
  "userId": "550e8400-e29b-41d4-a716-446655440000"
}
```

**Error Response (404 Not Found):**
```json
{
  "message": "Event not found"
}
```

---

### 3. Create Event

**Endpoint:** `POST /api/events`

**Authentication:** Required, Admin role only

**Request Header:**
- `Authorization: Bearer <accessToken>`

**Request Body:**
```json
{
  "title": "Tech Conference 2024",
  "description": "Annual tech conference",
  "eventDate": "2024-06-15T09:00:00Z",
  "location": "San Francisco, CA",
  "userId": "550e8400-e29b-41d4-a716-446655440000"
}
```

**Response (201 Created):**
```json
{
  "id": 1,
  "title": "Tech Conference 2024",
  "description": "Annual tech conference",
  "eventDate": "2024-06-15T09:00:00Z",
  "location": "San Francisco, CA",
  "userId": "550e8400-e29b-41d4-a716-446655440000"
}
```

**Error Response (401 Unauthorized):**
```json
{
  "message": "Unauthorized"
}
```

**Error Response (403 Forbidden):**
```json
{
  "message": "Access denied"
}
```

---

### 4. Update Event

**Endpoint:** `PUT /api/events/{id}`

**Parameters:**
- `id` (path): Event ID (integer)

**Authentication:** Required, Admin role only

**Request Header:**
- `Authorization: Bearer <accessToken>`

**Request Body:**
```json
{
  "id": 1,
  "title": "Tech Conference 2024 - Updated",
  "description": "Annual tech conference (updated description)",
  "eventDate": "2024-06-15T09:00:00Z",
  "location": "San Francisco, CA",
  "userId": "550e8400-e29b-41d4-a716-446655440000"
}
```

**Response (204 No Content):** No body

**Error Response (401 Unauthorized):**
```json
{
  "message": "Unauthorized"
}
```

---

### 5. Delete Event

**Endpoint:** `DELETE /api/events/{id}`

**Parameters:**
- `id` (path): Event ID (integer)

**Authentication:** Required, Admin role only

**Request Header:**
- `Authorization: Bearer <accessToken>`

**Response (204 No Content):** No body

**Error Response (401 Unauthorized):**
```json
{
  "message": "Unauthorized"
}
```

**Error Response (404 Not Found):**
```json
{
  "message": "Event not found"
}
```

---

## User Endpoints

### 1. Get All Users

**Endpoint:** `GET /api/users`

**Authentication:** Not required

**Response (200 OK):**
```json
[
  {
	"id": "550e8400-e29b-41d4-a716-446655440000",
	"email": "alice@example.com",
	"passwordHash": "$2a$11$...",
	"role": "User"
  }
]
```

---

### 2. Get User by ID

**Endpoint:** `GET /api/users/{id}`

**Parameters:**
- `id` (path): User ID (Guid)

**Response (200 OK):**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "alice@example.com",
  "passwordHash": "$2a$11$...",
  "role": "User"
}
```

---

### 3. Create User

**Endpoint:** `POST /api/users`

**Request Body:**
```json
{
  "email": "newuser@example.com",
  "passwordHash": "$2a$11$...",
  "role": "User"
}
```

**Response (201 Created):**
```json
{
  "id": "new-guid-here",
  "email": "newuser@example.com",
  "passwordHash": "$2a$11$...",
  "role": "User"
}
```

---

### 4. Update User

**Endpoint:** `PUT /api/users/{id}`

**Parameters:**
- `id` (path): User ID (Guid)

**Request Body:**
```json
{
  "id": "550e8400-e29b-41d4-a716-446655440000",
  "email": "updated@example.com",
  "passwordHash": "$2a$11$...",
  "role": "Admin"
}
```

**Response (204 No Content):** No body

---

### 5. Delete User

**Endpoint:** `DELETE /api/users/{id}`

**Parameters:**
- `id` (path): User ID (Guid)

**Response (204 No Content):** No body

---

## HTTP Status Codes

| Code | Meaning | Common Cause |
|------|---------|--------------|
| 200 | OK | Request successful |
| 201 | Created | Resource created successfully |
| 204 | No Content | Successful operation, no response body |
| 400 | Bad Request | Invalid input or validation failure |
| 401 | Unauthorized | Missing or invalid authentication |
| 403 | Forbidden | Authenticated but insufficient permissions |
| 404 | Not Found | Resource does not exist |
| 500 | Server Error | Internal server error |

---

## Authentication Flow Summary

### Step 1: Register or Login
```
POST /api/auth/register or /api/auth/login
→ Receive: accessToken (JWT, 15 min) + refreshToken (cookie, 7 days)
```

### Step 2: Call Protected Endpoints
```
GET /api/events
Authorization: Bearer <accessToken>
→ Server validates JWT, checks blacklist, authorizes request
```

### Step 3: Refresh After 15 Minutes
```
POST /api/auth/refresh
Cookie: refreshToken=...
→ Receive: New accessToken + New refreshToken (rotation)
```

### Step 4: Logout When Done
```
POST /api/auth/logout
Authorization: Bearer <accessToken>
→ Access token blacklisted, refresh token deleted
```

---

## CORS Configuration

**Allowed Origins:**
- `http://localhost:5173` (React development server)

**Allowed Methods:**
- GET, POST, PUT, DELETE

**Allowed Headers:**
- Content-Type
- Authorization

**Credentials:**
- Allowed (for cookies)

---

## Token Claims

### Access Token (JWT)

```json
{
  "sub": "550e8400-e29b-41d4-a716-446655440000",
  "email": "user@example.com",
  "role": "User",
  "type": "access",
  "aud": "EventBoardClient",
  "iss": "EventBoardApi",
  "exp": 1705423500,
  "iat": 1705422900
}
```

**Claims:**
- `sub` (subject): User ID
- `email`: User email
- `role`: User role (User or Admin)
- `type`: Token type (access)
- `aud` (audience): Intended recipient
- `iss` (issuer): Token issuer
- `exp` (expiration): Token expiration time
- `iat` (issued at): Token issue time

### Refresh Token

- **NOT a JWT** - Random cryptographic string
- **Format:** Base64 URL-safe encoded
- **Length:** 86 characters (512 bits)
- **Storage:** HttpOnly cookie or database

---

## Example cURL Commands

### Register
```bash
curl -X POST http://localhost:5000/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"SecurePass123!"}'
```

### Login
```bash
curl -X POST http://localhost:5000/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"user@example.com","password":"SecurePass123!"}'
```

### Get Events (With Token)
```bash
curl -X GET http://localhost:5000/api/events \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIs..."
```

### Refresh Token
```bash
curl -X POST http://localhost:5000/api/auth/refresh \
  -b "refreshToken=..."
```

### Logout
```bash
curl -X POST http://localhost:5000/api/auth/logout \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIs..."
```

### Create Event (Admin Only)
```bash
curl -X POST http://localhost:5000/api/events \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer eyJhbGciOiJIUzI1NiIs..." \
  -d '{
	"title":"New Event",
	"description":"Event description",
	"eventDate":"2024-06-15T09:00:00Z",
	"location":"San Francisco",
	"userId":"550e8400-e29b-41d4-a716-446655440000"
  }'
```

---

## Common Response Formats

### Success Response
```json
{
  "success": true,
  "message": "Operation successful",
  "data": {}
}
```

### Error Response
```json
{
  "success": false,
  "message": "Error description",
  "errors": {
	"field": ["error message"]
  }
}
```

### Unauthorized Response
```json
{
  "message": "Unauthorized"
}
```

### Forbidden Response
```json
{
  "message": "Access denied"
}
```

---

## API Documentation

For interactive API documentation, visit:
- **Swagger UI:** `http://localhost:5000/swagger`
- **ReDoc:** `http://localhost:5000/redoc`

---

## Rate Limiting

Currently: None (recommended to implement for production)

Suggested limits:
- `/api/auth/register`: 5 requests per hour per IP
- `/api/auth/login`: 5 failed attempts per 15 minutes per IP
- `/api/auth/refresh`: 60 requests per hour per user

---

## Security Headers

Recommended (implement in production):
- `Strict-Transport-Security`: max-age=31536000; includeSubDomains
- `X-Content-Type-Options`: nosniff
- `X-Frame-Options`: DENY
- `Content-Security-Policy`: default-src 'self'
- `X-XSS-Protection`: 1; mode=block

---

## Support

For issues or questions:
1. Check `docs/IMPLEMENTATION_SUMMARY.md` for usage guide
2. Review `docs/JWT_CONFIGURATION_GUIDE.md` for configuration
3. See `docs/JWT_REFRESH_PATTERN_COMPARISON.md` for compliance details
4. Check API logs for error details
