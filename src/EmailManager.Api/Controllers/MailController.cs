using EmailManager.Api.Contracts;
using EmailManager.Core.Dtos;
using EmailManager.Core.Entities;
using EmailManager.Core.Interfaces;
using EmailManager.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EmailManager.Api.Controllers;

[ApiController]
[Route("api/mail")]
public class MailController : ControllerBase
{
    private readonly EmailManagerDbContext _db;
    private readonly IEmailSender _emailSender;

    public MailController(EmailManagerDbContext db, IEmailSender emailSender)
    {
        _db = db;
        _emailSender = emailSender;
    }

    [HttpPost("{accountId:int}/send")]
    public async Task<ActionResult> SendEmail(
        int accountId,
        SendEmailRequest request,
        CancellationToken cancellationToken)
    {
        var account = await _db.MailAccounts.FirstOrDefaultAsync(a => a.Id == accountId, cancellationToken);
        if (account is null)
        {
            return NotFound();
        }

        var log = new SentEmailLog
        {
            MailAccountId = accountId,
            ToAddress = request.To,
            Subject = request.Subject,
        };

        try
        {
            await _emailSender.SendAsync(
                account,
                new OutgoingEmail(request.To, request.Subject, request.Body),
                cancellationToken);

            log.Succeeded = true;
        }
        catch (Exception ex)
        {
            log.Succeeded = false;
            log.ErrorMessage = ex.Message;
        }

        _db.SentEmailLogs.Add(log);
        await _db.SaveChangesAsync(cancellationToken);

        return log.Succeeded
            ? Ok(new { sent = true })
            : Problem(log.ErrorMessage, statusCode: 502);
    }

    [HttpGet("{accountId:int}/inbox")]
    public async Task<ActionResult<PagedResult<EmailMessageResponse>>> GetInbox(
        int accountId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(page, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = _db.Messages.AsNoTracking().Where(m => m.MailAccountId == accountId);

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(m => m.ReceivedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(m => new EmailMessageResponse(
                m.Id, m.MessageId, m.FromAddress, m.Subject, m.BodyPreview, m.ReceivedAtUtc))
            .ToListAsync(cancellationToken);

        return Ok(new PagedResult<EmailMessageResponse>(items, page, pageSize, totalCount));
    }
}
