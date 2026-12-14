# API documentation

Base URL locally: `http://localhost:5080`. Swagger UI: `/swagger`. OpenAPI JSON:
`/swagger/v1/swagger.json`. Health: `GET /health` (anonymous).

Enums are JSON strings: `"AU"`, `"Motor"`, `"Submitted"`, `"Approve"`. Dates are ISO 8601
UTC with a `Z` suffix. Amounts are decimal numbers in the market's currency.

## Authentication

Every endpoint except `POST /api/auth/login` and `GET /health` needs
`Authorization: Bearer <token>`. Role checks then apply per endpoint, and row scope per claim.

### POST /api/auth/login

Request:

```json
{ "email": "officer.au@chubb-demo.com", "password": "Chubb@2026" }
```

Response `200`:

```json
{
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAtUtc": "2026-12-14T22:00:00Z",
  "user": {
    "id": "…",
    "email": "officer.au@chubb-demo.com",
    "fullName": "Priya Nair",
    "role": "ClaimsOfficer",
    "market": "AU"
  }
}
```

Wrong password and unknown email both return `401` with the same message, so account
existence is not disclosed. Malformed input returns `400`.

### GET /api/auth/me

Returns the profile of the signed-in user.

## Errors

All errors use RFC 7807 `application/problem+json`:

```json
{
  "type": "https://httpstatuses.io/400",
  "title": "Business rule violated",
  "status": 400,
  "detail": "A decision requires at least one assessment.",
  "instance": "/api/claims/…/decision",
  "traceId": "0HNQ…"
}
```

Validation failures add an `errors` object keyed by property name:

```json
{
  "title": "Validation failed",
  "status": 400,
  "errors": { "Description": ["Describe the incident in at least 10 characters."] }
}
```

| Status | Meaning |
| --- | --- |
| 400 | Validation failed or a business rule blocked the action |
| 401 | Missing, invalid or expired token; or bad credentials |
| 403 | Authenticated but not allowed for this role, market or row |
| 404 | Claim, document or user not found |
| 409 | State conflict, duplicate claim number or concurrency conflict |
| 500 | Unexpected error, no internal details returned |

## Claims

| Method | Path | Roles | Description |
| --- | --- | --- | --- |
| POST | `/api/claims` | Claimant | Submit a claim in the caller's market |
| GET | `/api/claims` | All | Paged, filtered, scoped claim list |
| GET | `/api/claims/{id}` | All | Claim detail with history, documents and allowed actions |
| GET | `/api/claims/track/{claimNumber}` | All | Detail by claim number, same row scope |
| POST | `/api/claims/{id}/assign` | Officer, Manager | Assign to an officer |
| POST | `/api/claims/{id}/request-information` | Officer, Manager | Ask the claimant a question |
| POST | `/api/claims/{id}/information-responses` | Claimant | Answer an information request |
| POST | `/api/claims/{id}/assessment` | Officer, Manager | Record an assessment |
| POST | `/api/claims/{id}/decision` | Officer, Manager | Approve or reject |
| POST | `/api/claims/{id}/settlement` | Officer, Manager | Settle an approved claim |
| POST | `/api/claims/{id}/documents` | All who can view | Upload a document (multipart, field `file`) |
| GET | `/api/claims/{id}/documents` | All who can view | List documents |
| GET | `/api/claims/{id}/documents/{documentId}/download` | All who can view | Download the file |

### List query parameters

| Name | Default | Notes |
| --- | --- | --- |
| page | 1 | |
| pageSize | 20 | capped at 100 |
| market | – | `AU`, `SG`, `HK`, `MY`, `TH`, `ID` |
| claimType | – | `Motor`, `Property` |
| status | – | one of the seven statuses |
| assignedOfficerId | – | GUID |
| search | – | matches claim number or description |
| sortBy | createdAt | `claimNumber`, `status`, `estimatedLoss`, `updatedAt`, `createdAt` |
| sortDirection | desc | `asc` or `desc` |

Response shape:

```json
{
  "items": [ { "id": "…", "claimNumber": "CLM-AU-2026-00001", "status": "Submitted", "…": "…" } ],
  "page": 1,
  "pageSize": 20,
  "totalCount": 14,
  "totalPages": 1
}
```

### Create a claim

`POST /api/claims` as `claimant.au@chubb-demo.com`:

```json
{
  "market": "AU",
  "claimType": "Motor",
  "incidentDate": "2026-12-10T02:30:00Z",
  "description": "Hail damage to the roof and bonnet during a storm in western Sydney.",
  "location": "Parramatta, NSW",
  "estimatedLoss": 7200
}
```

`201 Created` with the claim summary and a `Location` header. A claimant can only submit in
their own market. Incident dates in the future are rejected. Description must be 10–2000
characters, location at most 200, estimated loss 0–100,000,000.

### Detail

`ClaimDetailDto` includes `rowVersion` (informational), `allowedActions` (for example
`["assign","request-information","assessment","upload-document"]`), `statusHistory`,
`documents`, `assessments`, `decisions` and `informationRequests`.

### Assign

```json
{ "officerId": "…" }
```

Officers may assign only to themselves, only claims in their own market, and only while the
claim is unassigned or already theirs. Managers may assign to any active officer in the
claim's market. Another market returns `409`.

### Request information

```json
{ "question": "Please upload the panel beater quote and two photos of the hail damage." }
```

Minimum 10 characters. The claim moves to `InformationRequired`.

### Respond to information

```json
{ "informationRequestId": "…", "response": "Quote and photos uploaded as requested." }
```

Only the owning claimant can answer. The last pending answer moves the claim back to
`UnderReview`.

### Assessment

```json
{
  "damageDescription": "Dent repairs to the bonnet and roof; no structural damage found.",
  "assessedAmount": 6900,
  "recommendation": "Approve",
  "remarks": "Within market repair rates."
}
```

Damage description is at least 10 characters and the amount cannot be negative. The claim
moves to `Assessment`.

### Decision

```json
{ "decisionType": "Approved", "approvedAmount": 6900, "remarks": "Approved at the assessed amount." }
```

An approval needs a positive amount that does not exceed the assessed amount or the estimate.
A decision needs an existing assessment. The claim moves to `Approved` or `Rejected`.

### Settlement

```json
{ "settlementAmount": 6900, "settlementDate": "2026-12-14T00:00:00Z", "remarks": "Paid to the policyholder." }
```

The claim must be `Approved`. The amount must be positive and no more than the approved
amount. The date cannot be before the decision date (date-only comparison) and cannot be in
the future. The claim moves to `Settled` and cannot be settled again.

### Documents

Multipart form with a `file` field. Allowed: `.pdf`, `.jpg`, `.jpeg`, `.png`, `.docx`; maximum
10 MB. Uploads are refused on rejected or settled claims. The file is stored on the server
disk; the download endpoint streams it with the original file name.

`POST /api/claims/{id}/documents` returns `201`:

```json
{
  "id": "…",
  "fileName": "repair-quote.pdf",
  "contentType": "application/pdf",
  "sizeBytes": 24810,
  "uploadedById": "…",
  "uploadedByName": "Priya Nair",
  "uploadedAtUtc": "2026-12-14T09:12:00Z"
}
```

`GET /api/claims/{id}/documents` returns an array of the same object. A rejected extension
returns `400` with `errors.file`. `GET /api/claims/{id}/documents/{documentId}/download`
returns the bytes with the stored content type and the original file name.

### Health

`GET /health` is anonymous and returns `{ "status": "ok", "utcNow": "…" }`. It is not an
authorised endpoint and does not test the database.

## Dashboard

Roles: Claims officer and Manager only. A claimant receives `403`.
Officers see only their own market regardless of the filter.

| Method | Path | Description |
| --- | --- | --- |
| GET | `/api/dashboard/summary` | Counts and exposures |
| GET | `/api/dashboard/workload` | Per-officer workload |
| GET | `/api/dashboard/claims-by-status` | All seven statuses, including zero rows |
| GET | `/api/dashboard/exposure-by-market` | Exposure per APAC market |

Common filters: `market`, `claimType`, `createdFrom`, `createdTo` (ISO UTC).

Summary response fields:

- `totalClaims`, `activeClaims` (Submitted, Under review, Information required, Assessment)
- `awaitingInformation`, `awaitingAssessment`, `approvedClaims`, `rejectedClaims`,
  `settledClaims`
- `outstandingEstimatedExposure`: sum of `estimatedLoss` for active claims only
- `approvedButUnsettledExposure`: sum of approved amounts on `Approved` claims
- `settledAmount`: sum of settlement amounts on `Settled` claims
- `processedEvents`, `pendingEvents`, `asOfUtc`

Approved claims are not counted in the estimated exposure, so the two figures never double
count the same claim. Amounts from different markets are added without FX conversion.

## Notifications

| Method | Path | Roles | Description |
| --- | --- | --- | --- |
| GET | `/api/notifications` | All | Latest 50 in-app notifications for the caller |

Notifications are produced by the outbox worker a few seconds after each workflow action.

## Example requests

```bash
TOKEN=$(curl -s http://localhost:5080/api/auth/login \
  -H "Content-Type: application/json" \
  -d '{"email":"manager.apac@chubb-demo.com","password":"Chubb@2026"}' | jq -r .token)

curl -s http://localhost:5080/api/dashboard/summary -H "Authorization: Bearer $TOKEN"
curl -s "http://localhost:5080/api/claims?market=SG&status=InformationRequired" \
  -H "Authorization: Bearer $TOKEN"
```
