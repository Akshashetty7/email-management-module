# Email Management Module

A small ASP.NET Core Web API demonstrating multi-protocol email handling: sending via SMTP and receiving via IMAP or POP3, using [MailKit](https://github.com/jstedfast/MailKit). Built as a personal, from-scratch project — no code from any employer codebase.

## Why this exists

Real email-integration backends typically need to talk to multiple protocols against multiple accounts: send outbound mail over SMTP, and pull inbound mail over IMAP or POP3 depending on the provider. This project demonstrates that pattern with a protocol-agnostic core and pluggable implementations per protocol.

## Architecture

```
EmailManager.Api             ASP.NET Core Web API — controllers, DI wiring, Swagger
EmailManager.Core            Domain entities, DTOs, and the IEmailSender / IEmailReceiver interfaces
EmailManager.Infrastructure  EF Core DbContext, SQL Server migrations, MailKit-based SMTP/IMAP/POP3
                              implementations, and a background polling service
EmailManager.Tests           xUnit tests for the sync service's upsert/dedupe logic
```

The core abstraction is `IEmailReceiver`, implemented once per protocol (`ImapEmailReceiver`, `Pop3EmailReceiver`). The rest of the app — the sync service, the background poller, the API — only depends on the interface, so which protocol a given `MailAccount` uses is just a value on that account, not a branch in application logic.

- **`MailAccount`** — one configured mailbox: SMTP settings for sending, IMAP/POP3 settings for receiving.
- **`EmailMessage`** — a normalized inbound message, deduplicated by `(MailAccountId, MessageId)` so repeated polls don't create duplicates.
- **`SentEmailLog`** — a record of every send attempt, success or failure.
- **`MailPollingBackgroundService`** — wakes up every 2 minutes and syncs all active accounts.
- **`MailSyncService`** — the upsert logic: fetches via the account's receiver, skips messages already stored.

## Local testing with smtp4dev

Sending real email to a real inbox isn't something to wire into a demo project. Instead this uses [smtp4dev](https://github.com/rnwood/smtp4dev), an open-source fake mail server that accepts SMTP (send) and also exposes an IMAP server so the same message can be read back — a full send/receive round trip with no real mail provider or credentials involved.

```bash
docker compose up -d
```

This starts smtp4dev with:
- SMTP on `localhost:2525`
- IMAP on `localhost:1143`
- A web UI at `http://localhost:5000` to see captured mail visually

smtp4dev's IMAP server accepts any non-empty username/password — it isn't a real security boundary, just a local test double.

## Running the API

Requirements: .NET 8 SDK, SQL Server LocalDB, Docker.

```bash
docker compose up -d
dotnet ef database update --project src/EmailManager.Infrastructure --startup-project src/EmailManager.Api
dotnet run --project src/EmailManager.Api
```

Then open `http://localhost:{port}/swagger` for interactive API docs.

### Example flow

```bash
# Register a mailbox pointing at local smtp4dev
curl -X POST http://localhost:5299/api/mail-accounts \
  -H "Content-Type: application/json" \
  -d '{
    "displayName": "Local test",
    "emailAddress": "aksha@example.test",
    "receiveProtocol": "Imap",
    "receiveHost": "localhost",
    "receivePort": 1143,
    "receiveUseSsl": false,
    "smtpHost": "localhost",
    "smtpPort": 2525,
    "smtpUseSsl": false,
    "username": "aksha",
    "password": "anything"
  }'

# Send an email through it
curl -X POST http://localhost:5299/api/mail/1/send \
  -H "Content-Type: application/json" \
  -d '{"to":"someone@example.test","subject":"Hello","body":"Test message"}'

# Sync (pull new messages via IMAP) and read the stored inbox
curl -X POST http://localhost:5299/api/mail-accounts/1/sync
curl "http://localhost:5299/api/mail/1/inbox"
```

## Tests

```bash
dotnet test
```

Covers `MailSyncService`'s upsert/dedupe logic and protocol-not-registered error handling, using an in-memory EF Core provider and a fake `IEmailReceiver` — no live network or Docker dependency in the test suite itself.

## Note on credentials

`MailAccount.Password` is stored as plain text in this demo for simplicity. A production version would encrypt it at rest or store it in a secrets manager rather than the database directly.
