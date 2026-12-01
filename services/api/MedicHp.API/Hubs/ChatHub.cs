using System.Security.Claims;
using MedicHp.Application.Common;
using MedicHp.Domain.Entities.Messaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace MedicHp.API.Hubs;

[Authorize]
public class ChatHub : Hub
{
    private readonly IGenericRepository<Conversation> _conversationRepository;

    public ChatHub(IGenericRepository<Conversation> conversationRepository)
    {
        _conversationRepository = conversationRepository;
    }

    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.AddToGroupAsync(Context.ConnectionId, $"User_{userId}");
        }
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        var userId = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!string.IsNullOrEmpty(userId))
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"User_{userId}");
        }
        await base.OnDisconnectedAsync(exception);
    }
    
    public async Task JoinConversation(Guid conversationId)
    {
        var userIdStr = Context.User?.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (!Guid.TryParse(userIdStr, out var userId))
        {
            throw new HubException("Unauthorized.");
        }

        var conversation = await _conversationRepository.GetByIdAsync(conversationId);
        if (conversation == null || (conversation.PatientId != userId && conversation.DoctorId != userId))
        {
            throw new HubException("Access denied to conversation.");
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, $"Conversation_{conversationId}");
    }
    
    public async Task LeaveConversation(Guid conversationId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, $"Conversation_{conversationId}");
    }
}
