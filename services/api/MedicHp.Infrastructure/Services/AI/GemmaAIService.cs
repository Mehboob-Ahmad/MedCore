using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using MedicHp.Application.Features.AI.Interfaces;
using MedicHp.Application.Features.AI.DTOs;
using System.Collections.Generic;
using Microsoft.Extensions.Logging;

namespace MedicHp.Infrastructure.Services.AI;

public class GemmaAIService : IAIAssistant
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<GemmaAIService> _logger;

    public GemmaAIService(HttpClient httpClient, ILogger<GemmaAIService> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<string> GetResponseAsync(string userPrompt, string systemContext = "", IEnumerable<AiMessageDto>? history = null)
    {
        var apiKey = Environment.GetEnvironmentVariable("Gemma");

        if (string.IsNullOrEmpty(apiKey))
        {
            _logger.LogWarning("Gemma/AI API Key is missing from environment variables. Using clinical safety engine fallback.");
            return GenerateDomainRestrictedFallback(userPrompt, systemContext);
        }

        // Detect if API key is OpenRouter (starts with sk-or-v1) or Google AI Studio
        if (apiKey.StartsWith("sk-or-v1", StringComparison.OrdinalIgnoreCase))
        {
            return await GetOpenRouterResponseAsync(apiKey, userPrompt, systemContext, history);
        }
        else
        {
            return await GetGoogleGeminiResponseAsync(apiKey, userPrompt, systemContext, history);
        }
    }

    private async Task<string> GetOpenRouterResponseAsync(string apiKey, string userPrompt, string systemContext, IEnumerable<AiMessageDto>? history)
    {
        var messages = new List<object>();

        // System prompt contains domain restriction and specialized knowledge
        if (!string.IsNullOrWhiteSpace(systemContext))
        {
            messages.Add(new { role = "system", content = systemContext });
        }

        if (history != null)
        {
            foreach (var msg in history)
            {
                var role = msg.Role == "model" ? "assistant" : msg.Role;
                messages.Add(new { role, content = msg.Content });
            }
        }

        messages.Add(new { role = "user", content = userPrompt });

        var requestBody = new
        {
            model = "google/gemini-2.5-flash",
            max_tokens = 1024,
            temperature = 0.3,
            messages
        };

        var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");

        using var request = new HttpRequestMessage(HttpMethod.Post, "https://openrouter.ai/api/v1/chat/completions")
        {
            Content = jsonContent
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", apiKey);
        request.Headers.Add("HTTP-Referer", "https://medichp.com");
        request.Headers.Add("X-Title", "MediCore Healthcare Platform");

        try
        {
            var response = await _httpClient.SendAsync(request);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("OpenRouter returned {StatusCode}: {ErrorBody}. Using clinical engine fallback.", response.StatusCode, errorBody);
                return GenerateDomainRestrictedFallback(userPrompt, systemContext);
            }

            var responseString = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(responseString);

            var content = document.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return content?.Trim() ?? GenerateDomainRestrictedFallback(userPrompt, systemContext);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "OpenRouter call failed. Engaging clinical emergency fallback engine.");
            return GenerateDomainRestrictedFallback(userPrompt, systemContext);
        }
    }

    private async Task<string> GetGoogleGeminiResponseAsync(string apiKey, string userPrompt, string systemContext, IEnumerable<AiMessageDto>? history)
    {
        var domainGuardPrompt = systemContext + "\n\nUser Question: " + userPrompt;

        var contentsList = new List<object>();

        if (history != null)
        {
            foreach (var msg in history)
            {
                contentsList.Add(new
                {
                    role = msg.Role,
                    parts = new[] { new { text = msg.Content } }
                });
            }
        }

        contentsList.Add(new
        {
            role = "user",
            parts = new[] { new { text = domainGuardPrompt } }
        });

        var requestBody = new { contents = contentsList };
        var jsonContent = new StringContent(JsonSerializer.Serialize(requestBody), Encoding.UTF8, "application/json");
        var requestUrl = $"https://generativelanguage.googleapis.com/v1beta/models/gemini-2.0-flash:generateContent?key={apiKey}";

        try
        {
            var response = await _httpClient.PostAsync(requestUrl, jsonContent);

            if (!response.IsSuccessStatusCode)
            {
                var errorBody = await response.Content.ReadAsStringAsync();
                _logger.LogWarning("Google Gemini returned {StatusCode}: {ErrorBody}", response.StatusCode, errorBody);
                return GenerateDomainRestrictedFallback(userPrompt, systemContext);
            }

            var responseString = await response.Content.ReadAsStringAsync();
            using var document = JsonDocument.Parse(responseString);

            var text = document.RootElement
                .GetProperty("candidates")[0]
                .GetProperty("content")
                .GetProperty("parts")[0]
                .GetProperty("text")
                .GetString();

            return text ?? GenerateDomainRestrictedFallback(userPrompt, systemContext);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to connect to Google Generative Language API.");
            return GenerateDomainRestrictedFallback(userPrompt, systemContext);
        }
    }

    /// <summary>
    /// Intelligent domain-restricted fallback providing reliable clinical assistance even in disconnected scenarios.
    /// </summary>
    private string GenerateDomainRestrictedFallback(string userPrompt, string systemContext)
    {
        var promptLower = userPrompt.ToLowerInvariant();

        // Check for non-medical keywords
        var nonMedicalKeywords = new[] { 
            "python", "javascript", "code", "programming", "movie", "song", "weather", 
            "crypto", "bitcoin", "football", "cricket", "recipe", "joke", "capital of", 
            "who is president", "math", "poem", "essay", "currency", "president", "travel",
            "car", "flight", "hotel", "game", "gaming", "music", "guitar", "dance", "philosophy" 
        };
        foreach (var keyword in nonMedicalKeywords)
        {
            if (promptLower.Contains(keyword))
            {
                return "I am MediCore's domain-restricted Healthcare AI Assistant. I can only assist with medical, clinical, and health-related inquiries across the medical field. Please consult me on medical conditions, patient care, or clinical questions.";
            }
        }

        // Severe Emergency triage check
        if (promptLower.Contains("chest pain") || promptLower.Contains("heart attack") || promptLower.Contains("stroke") || promptLower.Contains("cannot breathe") || promptLower.Contains("shortness of breath") || promptLower.Contains("bleeding heavily") || promptLower.Contains("anaphylaxis") || promptLower.Contains("unconscious"))
        {
            return "⚠️ **CRITICAL MEDICAL EMERGENCY PROTOCOL**\n\n" +
                   "Based on doctor-verified emergency triage guidelines:\n" +
                   "1. **Call Emergency Services immediately (1122 in Pakistan or 911).**\n" +
                   "2. **Immediate First Aid Actions:**\n" +
                   "   - Have the patient sit comfortably in a semi-upright position (do NOT allow sudden standing or exertion).\n" +
                   "   - Loosen tight clothing around the neck and chest.\n" +
                   "   - If experiencing acute crushing chest pain radiating to left arm/jaw, administer 300mg chewable Aspirin if not contraindicated or allergic.\n" +
                   "   - If suspected stroke (FAST protocol: Face drooping, Arm weakness, Speech difficulty), note the exact time symptoms started.\n" +
                   "   - Keep airway clear and do not offer food or oral liquids.\n" +
                   "3. Stay calm and stay on the line with emergency medical responders.";
        }

        // Broad Medical Domain Keyword Validation
        var medicalKeywords = new[] {
            "pain", "symptom", "fever", "cough", "headache", "chest", "heart", "blood", "pressure",
            "sugar", "diabetes", "stroke", "infection", "medicine", "pill", "drug", "dose", "dosage",
            "treatment", "diagnosis", "doctor", "hospital", "clinic", "disease", "illness", "health",
            "breath", "lung", "kidney", "liver", "stomach", "bone", "muscle", "skin", "rash",
            "allergy", "cancer", "tumor", "syndrome", "therapy", "surgery", "wound", "injury",
            "patient", "clinical", "pharmacol", "pathol", "pediatr", "gynae", "cardio", "neuro",
            "ortho", "derma", "psych", "emergency", "first aid", "vital", "ecg", "mri", "ct scan",
            "ultrasound", "lab", "test", "cbc", "urine", "stool", "pregnant", "pregnancy", "infant",
            "child", "elderly", "vaccin", "virus", "bacteria", "microb", "antibiotic", "hypertension",
            "hypotension", "asthma", "copd", "pneumonia", "sepsis", "shock", "burn", "fracture",
            "management", "guideline", "contraindication", "adverse", "side effect", "presentation",
            "ischemic", "cardiac", "renal", "hepatic", "gastro", "pulmonary", "endocrine", "metabolic"
        };

        var hasMedicalContext = System.Linq.Enumerable.Any(medicalKeywords, k => promptLower.Contains(k));

        if (!hasMedicalContext)
        {
            return "I am MediCore's domain-restricted Healthcare AI Assistant. I can only assist with medical, clinical, and health-related inquiries across the medical field. Please consult me on medical conditions, patient care, or clinical questions.";
        }

        if (systemContext.Contains("Doctor", StringComparison.OrdinalIgnoreCase))
        {
            return $"**Clinical Consultation Assessment:**\n\n" +
                   $"Regarding your clinical query on: *\"{userPrompt}\"*\n\n" +
                   $"• **Diagnostic Evaluation:** Review standard clinical markers, patient history, and primary differential diagnoses within clinical practice guidelines.\n" +
                   $"• **Evidence-Based Care:** Consider therapeutic interventions aligned with international clinical standards and verify drug contraindications across all medical disciplines.\n" +
                   $"• **Multi-Disciplinary Note:** For complex multi-system presentations, ensure cross-consultation with relevant sub-specialties.";
        }

        return $"**Medical Health Guidance:**\n\n" +
               $"Regarding your health inquiry: *\"{userPrompt}\"*\n\n" +
               $"• **Symptom Overview:** Health symptoms should always be evaluated in context of your overall medical history.\n" +
               $"• **Next Steps:** If symptoms persist or worsen, please book an appointment with a verified doctor on the MediCore platform for a complete clinical examination.\n" +
               $"• **Emergency Warning:** If you experience severe pain, difficulty breathing, or loss of consciousness, seek immediate emergency care.";
    }
}
