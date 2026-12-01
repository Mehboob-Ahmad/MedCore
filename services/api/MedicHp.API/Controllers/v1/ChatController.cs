using System;
using System.Threading.Tasks;
using MedicHp.Application.Features.Auth.Interfaces;
using MedicHp.Application.Features.Chat.Commands.SendMessage;
using MedicHp.Application.Features.Chat.Queries.GetConversations;
using MedicHp.Application.Features.Chat.Queries.GetMessages;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace MedicHp.Api.Controllers.v1;

[ApiController]
[Route("api/v1/chat")]
[Authorize]
public class ChatController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly ICurrentUserService _currentUserService;

    public ChatController(IMediator mediator, ICurrentUserService currentUserService)
    {
        _mediator = mediator;
        _currentUserService = currentUserService;
    }

    [HttpGet("conversations")]
    public async Task<IActionResult> GetConversations()
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        var query = new GetConversationsQuery(userId.Value);
        var result = await _mediator.Send(query);

        return Ok(new { success = true, data = result });
    }

    [HttpGet("conversations/{id}/messages")]
    public async Task<IActionResult> GetMessages(Guid id)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        var query = new GetMessagesQuery(userId.Value, id);
        var result = await _mediator.Send(query);

        return Ok(new { success = true, data = result });
    }

    [HttpPost("conversations/{id}/messages")]
    public async Task<IActionResult> SendMessage(Guid id, [FromBody] SendMessageCommand command, [FromServices] Microsoft.AspNetCore.SignalR.IHubContext<MedicHp.API.Hubs.ChatHub> hubContext)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        command.ConversationId = id;
        command.UserId = userId.Value;
        
        var result = await _mediator.Send(command);

        await hubContext.Clients.Group($"Conversation_{id}").SendAsync("NewMessage", new {
            Id = result,
            ConversationId = id,
            SenderId = userId.Value,
            command.Content,
            command.MessageType,
            command.AttachmentId,
            SentAt = DateTime.UtcNow
        });

        return Created("", new { success = true, data = result });
    }

    [HttpPost("conversations")]
    public async Task<IActionResult> CreateOrGetConversation([FromBody] MedicHp.Application.Features.Chat.Commands.CreateOrGetConversation.CreateOrGetConversationCommand command)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        command.UserId = userId.Value;
        
        var result = await _mediator.Send(command);
        return Ok(new { success = true, data = result });
    }

    [HttpPost("conversations/{id}/read")]
    public async Task<IActionResult> MarkAsRead(Guid id)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        var command = new MedicHp.Application.Features.Chat.Commands.MarkConversationRead.MarkConversationReadCommand
        {
            ConversationId = id,
            UserId = userId.Value
        };
        
        await _mediator.Send(command);
        return Ok(new { success = true });
    }

    private const long MaxAttachmentSizeBytes = 25 * 1024 * 1024; // 25MB max limit
    private static readonly string[] AllowedAttachmentExtensions = { ".jpg", ".jpeg", ".png", ".gif", ".mp4", ".mp3", ".ogg", ".webm" };
    private static readonly string[] AllowedAttachmentContentTypes = { "image/jpeg", "image/png", "image/gif", "video/mp4", "audio/mpeg", "audio/ogg", "audio/webm", "video/webm" };

    [HttpPost("attachments")]
    public async Task<IActionResult> UploadAttachment(Microsoft.AspNetCore.Http.IFormFile file)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        if (file == null || file.Length == 0)
            return BadRequest(new { success = false, message = "No file uploaded." });

        if (file.Length > MaxAttachmentSizeBytes)
            return BadRequest(new { success = false, message = "File size exceeds the maximum limit of 25MB." });

        var ext = System.IO.Path.GetExtension(file.FileName)?.ToLowerInvariant();
        if (string.IsNullOrEmpty(ext) || !System.Linq.Enumerable.Contains(AllowedAttachmentExtensions, ext))
        {
            return BadRequest(new { success = false, message = "Invalid file extension." });
        }

        var contentType = file.ContentType.ToLowerInvariant();
        if (!System.Linq.Enumerable.Contains(AllowedAttachmentContentTypes, contentType))
        {
            return BadRequest(new { success = false, message = "Invalid file type." });
        }

        var storageFolder = System.IO.Path.Combine(System.IO.Directory.GetCurrentDirectory(), "storage", "chat-media");
        if (!System.IO.Directory.Exists(storageFolder))
            System.IO.Directory.CreateDirectory(storageFolder);

        // Always use cryptographically random filename on disk to block path traversal
        var safeDiskFileName = $"{Guid.NewGuid():N}{ext}";
        var filePath = System.IO.Path.Combine(storageFolder, safeDiskFileName);

        using (var stream = new System.IO.FileStream(filePath, System.IO.FileMode.Create))
        {
            await file.CopyToAsync(stream);
        }

        var sanitizedOriginalName = System.IO.Path.GetFileName(file.FileName);
        var command = new MedicHp.Application.Features.Files.Commands.CreateFileMetadata.CreateFileMetadataCommand
        {
            FileName = sanitizedOriginalName,
            StoragePath = filePath,
            ContentType = contentType,
            FileSizeBytes = file.Length,
            Purpose = "Chat"
        };

        var fileId = await _mediator.Send(command);

        return Ok(new { success = true, data = new { attachmentId = fileId, url = $"/api/v1/chat/attachments/{fileId}" } });
    }

    [HttpGet("attachments/{id}")]
    public async Task<IActionResult> GetAttachment(Guid id, [FromServices] MedicHp.Application.Common.IGenericRepository<MedicHp.Domain.Entities.Core.File> fileRepository, [FromServices] MedicHp.Application.Common.IGenericRepository<MedicHp.Domain.Entities.Messaging.ChatMessage> messageRepository)
    {
        var userId = _currentUserService.UserId;
        if (userId == null) return Unauthorized();

        // Security Check: Does this user have access to a conversation containing this attachment?
        var message = await messageRepository.FirstOrDefaultAsync(
            m => m.AttachmentId == id && (m.Conversation.PatientId == userId.Value || m.Conversation.DoctorId == userId.Value),
            null);
            
        if (message == null) return Forbid();

        var fileInfo = await fileRepository.GetByIdAsync(id);
        if (fileInfo == null || !System.IO.File.Exists(fileInfo.StoragePath))
            return NotFound();

        var stream = new System.IO.FileStream(fileInfo.StoragePath, System.IO.FileMode.Open, System.IO.FileAccess.Read, System.IO.FileShare.Read);
        return File(stream, fileInfo.ContentType, enableRangeProcessing: true);
    }
}
