# CartonCaps Referrals API – Coding Challenge

This repository contains the implementation of the **CartonCaps Referrals API**.

The goal of this project is to demonstrate:

- Clean Architecture principles
- Clear separation of concerns
- A realistic referral lifecycle
- Abuse and fraud prevention strategies
- Testability and developer experience

## Tech Stack

- **.NET 8 (ASP.NET Core Web API)**
- **Entity Framework Core (InMemory provider)**
- **JWT Authentication (fake but valid, for challenge purposes)**
- **Swagger / OpenAPI**
- **xUnit + Moq**

## Important

This project targets **.NET 8**. You must have the .NET 8 SDK and ASP.NET Core runtime installed.

## Prerequisites (macOS)

Verify you have .NET 8 installed:

```bash
dotnet --list-sdks
dotnet --list-runtimes
```

You should see something similar to:

```
Microsoft.NETCore.App 8.x.x
Microsoft.AspNetCore.App 8.x.x
```

If not installed, download from:  
[https://dotnet.microsoft.com/en-us/download/dotnet/8.0](https://dotnet.microsoft.com/en-us/download/dotnet/8.0)

## Getting Started

### 1. Clone the repository

```bash
git clone https://github.com/alher93/cartoncaps-referrals-api.git
cd cartoncaps-referrals-api
```

### 2. Restore dependencies

```bash
dotnet restore
```

### 3. Build the solution

```bash
dotnet build
```

### 4. Run tests

```bash
dotnet test
```

All tests should pass

### 5. Run the API

```bash
dotnet run --project src/Api/CartonCaps.Referrals.Api
```

The API will start on a local port (for example):

```
http://localhost:5191
```

Swagger UI will be available at:

```
http://localhost:5191/swagger
```

## Authentication (Fake but Valid JWT)

For the purpose of this challenge, authentication is mocked but realistic.

- The API expects a valid JWT
- The user is identified using the `sub` claim
- No external auth provider is required

### Generate a Fake JWT

You can generate JWT tokens using [token.dev](https://token.dev/)

**Important:** 

- Use the signature key

```
a-string-secret-at-least-256-bits-long
```
- Uncheck the **“Base64 encoded”** option. ***The key must be treated as plain UTF-8 text***

**Header**

```json
{
  "alg": "HS256",
  "typ": "JWT"
}
```

**Payload (example – User A)**

```json
{
  "sub": "user_123"
}
```

**Signature secret**

```
a-string-secret-at-least-256-bits-long
```

Copy the generated token and use it as:

```
Authorization: Bearer <TOKEN>
```

> You can generate multiple tokens with different `sub` values to simulate different users.

## End-to-End Flow (Step by Step)

This section describes the exact order in which endpoints should be called to simulate the full referral lifecycle.

### Step 1 – Create a Referral (Referrer User)

Generate Token A:

```json
{ "sub": "user_referrer" }
```

Call:

```
POST /api/referrals
Authorization: Bearer <Token A>
```

Response will include:
- `referralId`
- `referralLink`

**Save the `referralId`** – it will be needed later.

### Step 2 – Track Installation (Vendor Simulation)

This endpoint simulates the deep link vendor callback.

```
POST /api/referrals/track-install
```

**Headers:**

```
X-Vendor-API-Key: mock_vendor_key_12345
```

**Body:**

```json
{
  "sessionId": "session_abc123",
  "referralId": "<referralId-from-step-1>"
}
```

- No JWT required
- Moves referral from `PENDING` → `INSTALLED`

### Step 3 – Validate Session (During Signup)

```
GET /api/referrals/validate-session/session_abc123
```

- Anonymous endpoint
- Confirms the referral session is valid and not expired

### Step 4 – Complete Referral (Referred User)

**Important:**  
The referrer and referee **must be different users**, otherwise the system will mark the referral as `FRAUD`.

Generate Token B:

```json
{ "sub": "user_referred" }
```

Call:

```
POST /api/referrals/complete-referral/session_abc123
Authorization: Bearer <Token B>
```

- Marks referral as `COMPLETED`
- Stores `refereeUserId`

### Step 5 – List Referrals (Back to Referrer)

Switch back to Token A:

```
GET /api/referrals
Authorization: Bearer <Token A>
```

You should now see:
- The referral created in Step 1
- Status = `COMPLETED`
- `refereeUserId` populated



## Database Choice

For simplicity and ease of evaluation:

- The API uses **Entity Framework Core InMemory**
- No external database is required
- Data resets on application restart

## Tests

Unit tests cover:
- Core domain rules
- Use cases
- Middleware behavior

Tests run using:

```bash
dotnet test
```

## API Specification

A full and detailed API contract is available in:

[API_SPEC.md](API_SPEC.md)

It includes:
- Lifecycle diagrams
- State transitions
- Abuse prevention rules
- Error handling
- Request/response examples

## Final Notes

- Authentication is mocked by design
- The architecture is production-ready and easily extensible
- External dependencies (Auth, User Profile, Deep Link vendor) are clearly isolated
