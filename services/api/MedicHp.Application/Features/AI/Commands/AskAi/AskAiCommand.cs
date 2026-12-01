using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MedicHp.Application.Common;
using MedicHp.Application.Features.AI.DTOs;
using MedicHp.Application.Features.AI.Interfaces;
using MedicHp.Domain.Entities.Clinical;
using MedicHp.Domain.Entities.Core;
using Microsoft.EntityFrameworkCore;

namespace MedicHp.Application.Features.AI.Commands.AskAi;

public class AskAiCommand : IRequest<string>
{
    public Guid UserId { get; set; }
    public string Prompt { get; set; } = string.Empty;
}

public class AskAiCommandHandler : IRequestHandler<AskAiCommand, string>
{
    private readonly IAIAssistant _aiAssistant;
    private readonly IGenericRepository<AiChatMessage> _aiMessageRepository;
    private readonly IGenericRepository<User> _userRepository;
    private readonly ISystemLogService _systemLogService;

    public AskAiCommandHandler(
        IAIAssistant aiAssistant, 
        IGenericRepository<AiChatMessage> aiMessageRepository,
        IGenericRepository<User> userRepository,
        ISystemLogService systemLogService)
    {
        _aiAssistant = aiAssistant;
        _aiMessageRepository = aiMessageRepository;
        _userRepository = userRepository;
        _systemLogService = systemLogService;
    }

    public async Task<string> Handle(AskAiCommand request, CancellationToken cancellationToken)
    {
        // 1. Fetch user details to determine role and specialization
        var user = await _userRepository.FirstOrDefaultAsync(
            u => u.Id == request.UserId,
            include: q => q.Include(u => u.UserRoles).ThenInclude(ur => ur.Role)
                           .Include(u => u.DoctorProfile),
            cancellationToken: cancellationToken);

        var isDoctor = user?.UserRoles?.Any(ur => ur.Role?.NormalizedName == "DOCTOR") == true;
        var doctorSpecialization = user?.DoctorProfile?.Specialization ?? "General Practice";

        // 2. Fetch user's previous chat history for conversation continuity
        var history = await _aiMessageRepository.GetAsync(
            m => m.UserId == request.UserId,
            include: null,
            cancellationToken: cancellationToken);
            
        var dtos = history.OrderBy(m => m.CreatedAt).TakeLast(10).Select(m => new AiMessageDto
        {
            Role = m.Role,
            Content = m.Content
        }).ToList();

        // 3. Save user's incoming message
        var userMessage = new AiChatMessage
        {
            UserId = request.UserId,
            Role = "user",
            Content = request.Prompt
        };
        await _aiMessageRepository.AddAsync(userMessage, cancellationToken);

        string systemContext;

        if (isDoctor)
        {
            // Doctor Agent: Comprehensive Medical Field Knowledge (all medical/clinical domains)
            systemContext = $@"You are the MediCore Clinical AI Assistant for Dr. {user?.FirstName} {user?.LastName}.
MEDICAL DOMAIN SCOPE: You have comprehensive, evidence-based clinical knowledge covering the entire medical field (including Internal Medicine, Cardiology, Neurology, Pediatrics, Surgery, Pharmacology, Pathology, Emergency Medicine, Dermatology, Oncology, Obstetrics & Gynecology, Psychiatry, and other clinical disciplines). You assist with clinical differential diagnoses, international treatment guidelines, dosage calculations, pharmacological contraindications, lab workup interpretations, and patient care management across all medical disciplines.
STRICT DOMAIN RESTRICTION: You are strictly and exclusively restricted to the medical, clinical, and healthcare domain. You MUST firmly and politely decline ANY non-medical inquiry (such as software coding, computer programming, entertainment, sports, politics, financial advice, or general non-health trivia): 'As your Clinical AI Assistant, I am strictly domain-restricted to clinical medicine and healthcare practice.'
CLINICAL DATASET IMPACT: Your clinical Q&As contribute to the anonymized emergency medical dataset used to train the patient emergency triage agent.";

            _systemLogService.Log("INFO", "DoctorAI", 
                $"Doctor AI consultation by Dr. {user?.FirstName} {user?.LastName}", 
                $"Prompt: {request.Prompt}");
        }
        else
        {
            // Patient Agent: Medically restricted only, trained on doctor dataset for severe emergencies
            // Pull recent verified doctor clinical insights ONLY (never leak other patients' messages)
            var recentDoctorAnswers = await _aiMessageRepository.GetQueryable()
                .AsNoTracking()
                .Where(m => m.Role == "model" && m.UserId != request.UserId)
                .Join(
                    _userRepository.GetQueryable().AsNoTracking()
                        .Where(u => u.UserRoles.Any(ur => ur.Role.NormalizedName == "DOCTOR")),
                    m => m.UserId,
                    u => u.Id,
                    (m, u) => new { m.Content, m.CreatedAt })
                .OrderByDescending(x => x.CreatedAt)
                .Take(3)
                .Select(x => x.Content)
                .ToListAsync(cancellationToken);

            var doctorDatasetSummary = string.Join("\n---\n", recentDoctorAnswers);

            systemContext = $@"You are MediCore's Patient Health & Emergency AI Assistant.
STRICT DOMAIN RESTRICTION: You are strictly and exclusively restricted to human medical illnesses, symptoms, first-aid measures, health education, and platform doctor bookings.
MANDATORY REFUSAL RULE: If the user asks ANY non-medical question (such as computer programming, sports, movies, jokes, politics, business, general trivia), you MUST firmly refuse: 'I am MediCore's dedicated Medical AI Assistant and can only assist with medical questions, symptoms, illness guidance, and medical emergencies.'
TRAINED ON DOCTOR DATASET: You are trained on the clinical dataset and emergency protocols created by MediCore's verified specialist doctors:
[DOCTOR EMERGENCY DATASET]
{doctorDatasetSummary}
[END DATASET]
SEVERE EMERGENCY PROTOCOL:
If the patient reports or describes a severe medical emergency (such as severe crushing chest pain, difficulty breathing, suspected stroke signs F.A.S.T., anaphylactic shock, uncontrolled bleeding, poisoning, sudden numbness/paralysis, or severe burns):
1. Immediately prioritize life-saving first-aid guidelines derived from the doctor dataset.
2. Direct the patient with urgency to call emergency services immediately (1122 in Pakistan or 911) or proceed to the nearest emergency department without delay.
Always remind the patient that AI advice does not substitute for an in-person physical clinical examination, and encourage booking a doctor on MediCore.";

            _systemLogService.Log("INFO", "PatientAI", 
                $"Patient AI inquiry from {user?.FirstName ?? "Patient"}: {request.Prompt}");
        }

        // 4. Generate AI response
        var responseText = await _aiAssistant.GetResponseAsync(request.Prompt, systemContext, dtos);

        // 5. Save model response
        var aiMessage = new AiChatMessage
        {
            UserId = request.UserId,
            Role = "model",
            Content = responseText
        };
        await _aiMessageRepository.AddAsync(aiMessage, cancellationToken);

        return responseText;
    }
}
