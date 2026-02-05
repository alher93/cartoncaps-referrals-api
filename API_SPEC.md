# Carton Caps - Referral API

This document defines the REST API specification for the Carton Caps Referral feature. This functionality allows to the existing users invite new users via shareable deferred deep links and enables referred users to receive a customized onboarding experience after installing the app.

## Table of Contents

- [Assumptions](#assumptions)
- [High-Level Architecture](#high-level-architecture)
- [Referral Lifecycle](#referral-lifecycle)
- [Referral Flow](#referral-flow)
- [Security and Authentication](#security-and-authentication)
- [Endpoints Summary](#endpoints-summary)
- [Endpoint Details](#endpoint-details)
  - [Create Referral](#create-referral)
  - [List Referrals](#list-referrals)
  - [Track Installation](#track-installation)
  - [Validate Session](#validate-session)
  - [Complete Referral](#complete-referral)
- [Abuse Prevention](#abuse-prevention)
- [Deferred Deep Link Integration](#deferred-deep-link-integration)
- [Data Model](#data-model-high-level)

## Assumptions 

The following systems are out of the scope for this API:

- ***User Authentication***
- ***User Profile Service***: Here is the information of the user and where is the **Referral Code**.
- ***User Registration API***
- ***Referral Redemption***: The referral redemption is done in the scope of the user registration and in there is an internal call to the endpoint of this API to mark the referral as completed. 
- ***Third-Party Deferred Deep Link Vendor***

## High-Level Architecture

```mermaid
flowchart TB
    subgraph Client
        Mobile[Mobile App]
    end

    subgraph Backend
        API[Referral API]
        UserSvc[User Service Registration]
    end

    subgraph External
        Vendor[Deep Link Vendor]
    end

    Mobile <---> API
    API <---> Vendor
    Mobile --> UserSvc
```

## Referral Lifecycle 

### States

| State     | Description                                           |
|:----------|-------------------------------------------------------|
| PENDING   | Referral link created but not yet installed           |
| INSTALLED | App installed, deep link delivered, awaiting signup   |
| COMPLETED | Referred user successfully registered                 |
| EXPIRED   | Referral link or session expired                      |
| FRAUD     | Suspicious behavior detected (duplicate use, etc.)    |

### Transitions

```mermaid
flowchart TB
 
    subgraph S1["Normal Flow"]
        pending[PENDING] --> installed[INSTALLED]
        installed --> completed[COMPLETED]
    end

    subgraph S2["Fraud Flow"]
        pending1[PENDING] --> fraud[FRAUD]
        installed1[INSTALLED] --> fraud1[FRAUD]
    end

    subgraph S3["Expiration Flow"]
        pending2[PENDING] --> expired[EXPIRED]
        installed2[INSTALLED] --> expired1[EXPIRED]
    end

    %% Hide connector lines
    S1 --> S2
    S2 --> S3
    linkStyle 6,7 stroke-width:0,opacity:0

```

## Referral Flow

1. **Referrer** taps "Share Now"
2. App calls POST /api/referrals
3. API requests a deferred deep link from vendor
4. API stores referral record and returns shareable link
5. **Referrer** sends the link to **Referred**
6. **Referred** install the app from the store
7. Deep Link SDK passes installation event to the API
8. App is opened with referral context during first launch
9. App calls validate-session endpoint to confirm referral validity
10. App initiates registration with the referral context
11. User Registration Service calls complete-referral endpoint
12. Referral API updates status to COMPLETED

## Security and Authentication

Most endpoints require:

```
Authorization: Bearer <JWT>
```

The authenticated user is identified from the JWT token.

Some endpoints allow anonymous access:
- `POST /api/referrals/track-install` - Requires vendor API key
- `GET /api/referrals/validate-session/{sessionId}` - No authentication required

## Endpoints Summary

| Method           | Endpoint                           | Purpose                                                |
|:----------------:|----------------------------------|:-------------------------------------------------------|
| POST             | /api/referrals                     | Create a referral and generate shareable link         |
| GET              | /api/referrals                     | List all referrals for current user                   |
| POST             | /api/referrals/track-install       | Track installation (called by deep link vendor)       |
| GET              | /api/referrals/validate-session/{sessionId} | Validate installation session            |
| POST             | /api/referrals/complete-referral/{sessionId} | Complete a referral (called during signup) |

## Endpoint Details

### Create Referral

```
POST /api/referrals
```

Creates the referral, generates a deferred deep link and returns the necessary information for sharing via email, SMS or share sheet channels.

#### Request Headers

```
Authorization: Bearer <token>
Content-Type: application/json
```

#### Request Body

No body required.

#### Behavior

1. Retrieves the authenticated user's referral code from the User Profile Service using the UserId from the JWT token
2. Validates that the user hasn't exceeded the rate limit (max 5 referrals per 24 hours)
3. Requests a deferred deep link from the vendor with the referral ID as a parameter
4. Stores the referral in PENDING state with a 30-day expiration date
5. Returns referral details with share message templates

#### Success Response - 200 OK

```json
{
  "referralId": "550e8400-e29b-41d4-a716-446655440000",
  "referralCode": "XY7G4D",
  "referralLink": "https://cartoncaps.link/3d8fif6b9p/referralId={{ReferralId}}",
  "shareOptions": {
    "email": {
      "subject": "You're invited to try the Carton Caps app!",
      "body": "Hey! <br /> Join me in earning cash for our school using the Carton Caps app. It's an easy way to make the difference. All you have to do is buy Carton Caps participating products (like Cheerios!) and scan your grocery receipt. Carton Caps are worth $10 each and they add up fast! Twice a year, our school receives a check to help pay for whatever we need - equipment, supplies or experiences the kids love! <br /> Download the Carton Caps app here: {{link}}"
    },
    "message": "Hi! Join me in earning money for our school by using the Carton Caps app. It's an easy way to make the difference. Use the link below to download the Carton Caps app: {{link}}"
  },
  "createdAt": "2026-02-03T10:30:00Z",
  "expiresAt": "2026-03-05T10:30:00Z"
}
```

#### Error Responses

| Code | Reason                                       | 
|:----:|----------------------------------------------|
| 401  | Unauthorized (missing or invalid JWT)        |
| 424  | External dependency unavailable              |
| 429  | Referral Limit Reached                       |
| 500  | Internal server error                        |

---

### List Referrals

```
GET /api/referrals
```

Returns all referrals created by the authenticated user with pagination and optional status filtering.

#### Request Headers

```
Authorization: Bearer <token>
```

#### Query Parameters

| Name    | Type   | Description                    | Default | 
|---------|--------|--------------------------------|---------|
| status  | string | Filter by status (PENDING, INSTALLED, COMPLETED, EXPIRED, FRAUD) | (none) |
| limit   | int    | Number of results per page (1-100)       | 20      |
| offset  | int    | Pagination offset (0-based)               | 0       |

#### Behavior

1. Validates query parameters (limit must be 1-100, offset must be >= 0, status must be a valid ReferralStatus)
2. Queries all referrals for the authenticated user with optional status filter
3. Returns paginated results with total count

#### Success Response - 200 OK

```json
{
  "total": 2,
  "items": [
    {
      "referralId": "550e8400-e29b-41d4-a716-446655440000",
      "referrerUserId": "user_123",
      "referralCode": "XY7G4D",
      "refereeUserId": "user_456",
      "referralLink": "https://cartoncaps.link/3d8fif6b9p",
      "status": "COMPLETED",
      "expiresAt": "2026-03-05T10:30:00Z",
      "createdAt": "2026-02-03T10:30:00Z",
      "completedAt": "2026-02-03T11:30:00Z"
    },
    {
      "referralId": "660e8400-e29b-41d4-a716-446655440001",
      "referrerUserId": "user_123",
      "referralCode": "AB3H8F",
      "refereeUserId": null,
      "referralLink": "https://cartoncaps.link/4e9gjg7c0q",
      "status": "PENDING",
      "expiresAt": "2026-03-10T12:00:00Z",
      "createdAt": "2026-02-08T12:00:00Z",
      "completedAt": null
    }
  ]
}
```

#### Error Responses

| Code | Description                   |
|:----:|-------------------------------|
| 400  | Invalid query parameters      |
| 401  | Unauthorized                  |
| 500  | Internal server error         |

---

### Track Installation

```
POST /api/referrals/track-install
```

Called by the deep link vendor after the app is installed to track the installation and move the referral from PENDING to INSTALLED state.

#### Request Headers

```
X-Vendor-API-Key: mock_vendor_key_12345
Content-Type: application/json
```

**Note:** This endpoint allows anonymous access and must include the vendor API key for authentication.

#### Request Body

```json
{
  "sessionId": "session_abc123xyz",
  "referralId": "550e8400-e29b-41d4-a716-446655440000"
}
```

#### Behavior

1. Validates the vendor API key header
2. Retrieves the referral by ID
3. Validates that the referral is in PENDING state
4. Checks for duplicate sessionId - if found, marks referral as FRAUD
5. Checks if referral has expired - if so, marks as EXPIRED
6. If valid, stores the sessionId and marks referral as INSTALLED
7. Returns the session information

#### Success Response - 200 OK

```json
{
  "success": true,
  "sessionId": "session_abc123xyz",
  "referralId": "550e8400-e29b-41d4-a716-446655440000",
  "message": "Installation tracked successfully",
  "expiresAt": "2026-03-05T10:30:00Z"
}
```

#### Error Responses - Fraud Detected (409 Conflict)

```json
{
  "success": false,
  "sessionId": "session_abc123xyz",
  "referralId": null,
  "message": "Session ID has already been used, marked as fraud",
  "expiresAt": "0001-01-01T00:00:00"
}
```

#### Error Responses - Referral Expired (409 Conflict)

```json
{
  "success": false,
  "sessionId": null,
  "referralId": null,
  "message": "Referral has expired",
  "expiresAt": "0001-01-01T00:00:00"
}
```

#### Error Responses - Authentication Failure

| Code | Reason                   |
|:----:|--------------------------|
| 401  | Invalid or missing API key|
| 404  | Referral not found       |
| 500  | Internal server error    |

---

### Validate Session

```
GET /api/referrals/validate-session/{sessionId}
```

Validates that a session is in INSTALLED state and has not expired. Called during user registration to confirm the referral is valid before completing it.

#### Request Headers

None required (anonymous access allowed).

#### URL Parameters

| Name      | Type   | Description         | 
|-----------|--------|---------------------|
| sessionId | string | The session ID to validate |

#### Behavior

1. Retrieves the referral by sessionId
2. Validates that the referral is in INSTALLED state
3. Checks if the referral has expired - if so, marks as EXPIRED and returns error
4. If valid, returns the referral code and expiration time

#### Success Response - 200 OK

```json
{
  "isValid": true,
  "error": null,
  "sessionId": "session_abc123xyz",
  "referralCode": "XY7G4D",
  "expiresAt": "2026-03-05T10:30:00Z"
}
```

#### Error Responses - Expired Session (409 Conflict)

```json
{
  "isValid": false,
  "error": "Referral has expired",
  "sessionId": null,
  "referralCode": null,
  "expiresAt": null
}
```

#### Error Responses - Not Found/Invalid

| Code | Reason                                 |
|:----:|----------------------------------------|
| 400  | Session not found or invalid status    |
| 500  | Internal server error                  |

---

### Complete Referral

```
POST /api/referrals/complete-referral/{sessionId}
```

Called during user registration to mark the referral as COMPLETED. The authenticated user becomes the referee.

#### Request Headers

```
Authorization: Bearer <token>
```

#### URL Parameters

| Name      | Type   | Description         | 
|-----------|--------|---------------------|
| sessionId | string | The session ID to complete |

#### Request Body

No body required.

#### Behavior

1. Retrieves the referral by sessionId
2. Validates that the referral is in INSTALLED state
3. Checks if the referral has expired - if so, returns error with referralId
4. Validates that the current user has not already been referred (abuse prevention)
5. Validates that the referrer and referee are not the same user (fraud prevention)
6. If all checks pass, marks the referral as COMPLETED, stores the refereeUserId, and sets completedAt timestamp
7. Returns confirmation with the completed referral information

#### Success Response - 200 OK

```json
{
  "success": true,
  "message": "Referral completed successfully",
  "referralId": "550e8400-e29b-41d4-a716-446655440000",
  "completedAt": "2026-02-03T11:30:00Z"
}
```

#### Error Responses - Fraud Detection (409 Conflict)

```json
{
  "success": false,
  "message": "User has already been referred, marked as fraud",
  "referralId": "550e8400-e29b-41d4-a716-446655440000",
  "completedAt": "0001-01-01T00:00:00"
}
```

#### Error Responses - Same User (409 Conflict)

```json
{
  "success": false,
  "message": "Referrer and referee cannot be the same user, marked as fraud",
  "referralId": "550e8400-e29b-41d4-a716-446655440000",
  "completedAt": "0001-01-01T00:00:00"
}
```

#### Error Responses - Expired (409 Conflict)

```json
{
  "success": false,
  "message": "Referral has expired",
  "referralId": "550e8400-e29b-41d4-a716-446655440000",
  "completedAt": "0001-01-01T00:00:00"
}
```

#### Error Responses - Not Found/Invalid

| Code | Reason                                 |
|:----:|----------------------------------------|
| 400  | Session not found or invalid status    |
| 401  | Unauthorized                          |
| 500  | Internal server error                  |

---

## Abuse Prevention

### Rate Limiting

- Max 5 referrals per user per 24 hours
- Returns 429 Too Many Requests when exceeded

### Fraud Detection

The system detects and prevents several types of fraudulent behavior:

1. **Duplicate Session IDs**: If a sessionId is used more than once, the referral is marked as FRAUD
2. **User Already Referred**: If a user who has already been referred tries to use another referral code, it's marked as FRAUD
3. **Self-Referral**: If the referrer and referee are the same user, it's marked as FRAUD

### Expiration

- Default TTL: 30 days from creation
- Expired referrals cannot be completed or tracked
- Expired status can be set by multiple events (timeout, manual expiration)

### Single Use

- Each referral can only be successfully completed once
- Once COMPLETED, the referral cannot be reused
- Fraud and Expired referrals cannot transition to other states

## Deferred Deep Link Integration

The API integrates with a third-party vendor that:

- Creates deferred deep links with referral ID embedded
- Redirects users to the App Store for download
- Delivers referral data to the app on first launch
- Calls the track-install endpoint when the app is installed

### Vendor API Integration

The vendor is responsible for:
1. Creating a deep link containing the referral ID
2. Returning the link to the API
3. Monitoring installation events
4. Calling the track-install endpoint with sessionId and referralId

For the scope of this API, the vendor is mocked and allows testing the referral flow without a real vendor.

## Data Model (High Level)

### Referral Entity

```json
{
  "referralId": "uuid",
  "referrerUserId": "string",
  "refereeUserId": "string or null",
  "referralCode": "string",
  "sessionId": "string or null",
  "status": "PENDING | INSTALLED | COMPLETED | EXPIRED | FRAUD",
  "shareLink": "string",
  "createdAt": "datetime",
  "expiresAt": "datetime",
  "completedAt": "datetime or null"
}
```

### Status Transitions

```
PENDING -> INSTALLED -> COMPLETED (success path)
PENDING -> EXPIRED (timeout)
PENDING/INSTALLED -> FRAUD (abuse detection)
INSTALLED -> EXPIRED (timeout before completion)
```

## Response Formats

### Success Responses

All successful endpoint calls return HTTP 200 with a consistent structure containing:
- Request-specific data (e.g., referralId, items list)
- Timestamps (createdAt, expiresAt, completedAt when applicable)
- Share information for creation endpoint

### Error Responses

Errors are returned with appropriate HTTP status codes:
- **400 Bad Request**: Invalid parameters or invalid state (e.g., invalid query parameters, session not found)
- **401 Unauthorized**: Missing or invalid authentication (JWT or API key)
- **404 Not Found**: Resource not found (referral or session ID doesn't exist)
- **409 Conflict**: Conflict of state that prevents processing (fraud, already completed, already referred, expired, self-referral)
- **424 Failed Dependency**: External service unavailable (User Profile Service, Deep Link Vendor)
- **429 Too Many Requests**: Rate limit exceeded (>5 referrals per 24 hours)
- **500 Internal Server Error**: Server-side issues
