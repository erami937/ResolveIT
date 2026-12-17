using HelpDesk.Data;
using HelpDesk.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HelpDesk.Controllers;

[Authorize]
public class AttachmentController(
    ApplicationDbContext dbContext,
    TicketAuthorizationService ticketAuthorization,
    AttachmentStorageService attachmentStorage) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Download(
        int id,
        CancellationToken cancellationToken)
    {
        var attachment = await dbContext.TicketAttachments
            .AsNoTracking()
            .Include(attachment => attachment.Ticket)
            .SingleOrDefaultAsync(
                attachment => attachment.Id == id,
                cancellationToken);

        if (attachment is null)
        {
            return NotFound();
        }

        if (!ticketAuthorization.CanAccess(
            User,
            attachment.Ticket,
            TicketAccessAction.View))
        {
            return StatusCode(StatusCodes.Status403Forbidden);
        }

        try
        {
            var stream = await attachmentStorage.OpenReadAsync(
                attachment.StoredFileName,
                cancellationToken);

            return new FileStreamResult(stream, attachment.ContentType)
            {
                FileDownloadName = attachment.OriginalFileName,
                EnableRangeProcessing = false
            };
        }
        catch (FileNotFoundException)
        {
            return NotFound();
        }
        catch (AttachmentStorageException)
        {
            return NotFound();
        }
    }
}
