using EmailManager.Api.Contracts;
using EmailManager.Core.Entities;
using EmailManager.Infrastructure.Data;
using EmailManager.Infrastructure.Sync;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmailManager.Api.Controllers;

[ApiController]
[Route("api/mail-accounts")]
public class MailAccountsController : ControllerBase
{
    private readonly EmailManagerDbContext _db;
    private readonly MailSyncService _syncService;

    public MailAccountsController(EmailManagerDbContext db, MailSyncService syncService)
    {
        _db = db;
        _syncService = syncService;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MailAccountResponse>>> GetAccounts(CancellationToken cancellationToken)
    {
        var accounts = await _db.MailAccounts
            .Select(a => new MailAccountResponse(
                a.Id, a.DisplayName, a.EmailAddress, a.ReceiveProtocol, a.IsActive, a.LastSyncedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(accounts);
    }

    [HttpPost]
    public async Task<ActionResult<MailAccountResponse>> CreateAccount(
        CreateMailAccountRequest request,
        CancellationToken cancellationToken)
    {
        var account = new MailAccount
        {
            DisplayName = request.DisplayName,
            EmailAddress = request.EmailAddress,
            ReceiveProtocol = request.ReceiveProtocol,
            ReceiveHost = request.ReceiveHost,
            ReceivePort = request.ReceivePort,
            ReceiveUseSsl = request.ReceiveUseSsl,
            SmtpHost = request.SmtpHost,
            SmtpPort = request.SmtpPort,
            SmtpUseSsl = request.SmtpUseSsl,
            Username = request.Username,
            Password = request.Password,
        };

        _db.MailAccounts.Add(account);
        await _db.SaveChangesAsync(cancellationToken);

        var response = new MailAccountResponse(
            account.Id, account.DisplayName, account.EmailAddress,
            account.ReceiveProtocol, account.IsActive, account.LastSyncedAtUtc);

        return CreatedAtAction(nameof(GetAccounts), new { id = account.Id }, response);
    }

    [HttpPost("{id:int}/sync")]
    public async Task<ActionResult> SyncAccount(int id, CancellationToken cancellationToken)
    {
        var exists = await _db.MailAccounts.AnyAsync(a => a.Id == id, cancellationToken);
        if (!exists)
        {
            return NotFound();
        }

        var newMessageCount = await _syncService.SyncAccountAsync(id, cancellationToken);
        return Ok(new { newMessageCount });
    }

    [HttpDelete("{id:int}")]
    public async Task<ActionResult> DeactivateAccount(int id, CancellationToken cancellationToken)
    {
        var account = await _db.MailAccounts.FirstOrDefaultAsync(a => a.Id == id, cancellationToken);
        if (account is null)
        {
            return NotFound();
        }

        account.IsActive = false;
        await _db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}
