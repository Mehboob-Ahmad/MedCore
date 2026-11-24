"use client";

import { useState, useEffect, useRef } from "react";
import { AiService } from "@medichp/api-client";
import { 
  Sparkles, 
  Send, 
  Loader2, 
  User, 
  Bot, 
  ShieldAlert, 
  PhoneCall, 
  Database, 
  AlertTriangle, 
  HeartPulse, 
  Activity,
  CheckCircle2
} from "lucide-react";
import { Button } from "@medichp/ui";

export default function PatientAIPage() {
  const [messages, setMessages] = useState<any[]>([]);
  const [input, setInput] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [isInitializing, setIsInitializing] = useState(true);
  const messagesEndRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    fetchHistory();
  }, []);

  useEffect(() => {
    scrollToBottom();
  }, [messages, isLoading]);

  const scrollToBottom = () => {
    messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
  };

  const fetchHistory = async () => {
    try {
      const response = await AiService.getHistory();
      if (response.success && response.data) {
        setMessages(response.data);
      }
    } catch (error) {
      console.error("Failed to fetch chat history:", error);
    } finally {
      setIsInitializing(false);
    }
  };

  const handleSend = async (e?: React.FormEvent, suggestionText?: string) => {
    e?.preventDefault();
    const textToSend = suggestionText || input;
    if (!textToSend.trim() || isLoading) return;

    const userMessage = { role: "user", content: textToSend };
    setMessages((prev) => [...prev, userMessage]);
    setInput("");
    setIsLoading(true);

    try {
      const response = await AiService.ask(textToSend);
      if (response.success) {
        setMessages((prev) => [
          ...prev,
          { role: "model", content: response.data.answer }
        ]);
      }
    } catch (error: any) {
      console.error("Failed to get AI response:", error);
      setMessages((prev) => [
        ...prev,
        { role: "model", content: "I'm sorry, I'm having trouble connecting right now. If this is a medical emergency, please call 1122 or 911 immediately." }
      ]);
    } finally {
      setIsLoading(false);
    }
  };

  const emergencyActions = [
    { label: "🚨 Chest Pain First Aid", prompt: "I am experiencing acute chest pain radiating to my left arm. What emergency first aid should I take right now?" },
    { label: "🧠 Stroke Symptoms (FAST)", prompt: "Someone is showing face drooping and slurred speech. What is the emergency FAST stroke protocol?" },
    { label: "🫁 Shortness of Breath", prompt: "Severe shortness of breath and wheezing. What emergency positioning and steps are recommended?" },
    { label: "⚠️ Allergic Reaction / Anaphylaxis", prompt: "Severe allergic reaction with swelling and throat tightness. What emergency steps are needed?" },
    { label: "🩹 Severe Bleeding First Aid", prompt: "How do I control severe, continuous arterial bleeding while waiting for an ambulance?" }
  ];

  const generalQuestions = [
    "What are common causes of high fever with body chills?",
    "How do I prepare for a routine blood glucose test?",
    "What should I do if I missed my morning blood pressure dose?"
  ];

  return (
    <div className="flex flex-col h-[calc(100vh-140px)] bg-white dark:bg-slate-900 rounded-2xl shadow-sm border border-gray-200 dark:border-slate-800 overflow-hidden">
      {/* Header */}
      <div className="p-4 border-b border-gray-100 dark:border-slate-800 bg-gradient-to-r from-sky-50 via-white to-blue-50 dark:from-slate-800 dark:via-slate-900 dark:to-slate-800 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div className="flex items-center space-x-3">
          <div className="bg-[var(--color-primary-600)] p-2.5 rounded-xl text-white shadow-sm">
            <HeartPulse className="w-5 h-5 text-white" />
          </div>
          <div>
            <div className="flex items-center gap-2 flex-wrap">
              <h1 className="font-bold text-gray-900 dark:text-white text-base sm:text-lg">Medical &amp; Emergency AI Assistant</h1>
              <span className="px-2 py-0.5 rounded-full text-[11px] font-semibold bg-emerald-100 dark:bg-emerald-950/60 text-emerald-800 dark:text-emerald-300 border border-emerald-200 dark:border-emerald-800">
                Medical Domain Only
              </span>
            </div>
            <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
              Trained on Doctor Specialist Dataset &bull; Rapid Emergency Triage Protocols
            </p>
          </div>
        </div>

        {/* Emergency Callout */}
        <div className="flex items-center gap-2 px-3 py-1.5 rounded-xl bg-red-50 dark:bg-red-950/40 border border-red-200 dark:border-red-800 text-red-700 dark:text-red-300 text-xs">
          <PhoneCall className="w-3.5 h-3.5 text-red-600 animate-pulse" />
          <span className="font-semibold">Severe Emergency: Call 1122 / 911</span>
        </div>
      </div>

      {/* Dataset Training Notice */}
      <div className="bg-sky-50/70 dark:bg-sky-950/20 px-4 py-2 border-b border-sky-100 dark:border-slate-800 flex items-center justify-between text-xs text-sky-800 dark:text-sky-300">
        <div className="flex items-center gap-2">
          <Database className="w-3.5 h-3.5 text-[var(--color-primary-600)]" />
          <span>Connected to verified doctor clinical knowledge dataset for severe emergency response.</span>
        </div>
      </div>

      {/* Chat Area */}
      <div className="flex-1 overflow-y-auto p-4 sm:p-6 space-y-4">
        {isInitializing ? (
          <div className="flex flex-col justify-center items-center h-full gap-3">
            <Loader2 className="w-8 h-8 animate-spin text-[var(--color-primary-600)]" />
            <p className="text-sm text-gray-500">Connecting to Medical Knowledge Network...</p>
          </div>
        ) : messages.length === 0 ? (
          <div className="flex flex-col items-center justify-center h-full text-center max-w-2xl mx-auto space-y-6 py-4">
            <div className="bg-sky-50 dark:bg-slate-800 p-4 rounded-2xl ring-1 ring-sky-200 dark:ring-slate-700">
              <Bot className="w-10 h-10 text-[var(--color-primary-600)]" />
            </div>

            <div className="space-y-2">
              <h2 className="text-xl font-bold text-gray-900 dark:text-white">How can I assist your health today?</h2>
              <p className="text-sm text-gray-600 dark:text-gray-300 leading-relaxed max-w-lg">
                I am domain-restricted strictly to human illnesses, medical symptoms, first aid, and platform doctor bookings. In severe emergencies, I provide immediate life-saving doctor-verified triage.
              </p>
            </div>

            {/* Quick Emergency Triage */}
            <div className="w-full space-y-2 text-left">
              <div className="flex items-center gap-1.5 text-xs font-bold text-red-600 dark:text-red-400 uppercase tracking-wider">
                <AlertTriangle className="w-3.5 h-3.5" />
                <span>Severe Emergency Fast-Action Triggers</span>
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
                {emergencyActions.map((item, idx) => (
                  <button
                    key={idx}
                    type="button"
                    onClick={() => handleSend(undefined, item.prompt)}
                    className="p-3 text-xs text-left bg-red-50/70 hover:bg-red-100/90 dark:bg-red-950/20 dark:hover:bg-red-950/40 border border-red-200 dark:border-red-900/50 rounded-xl transition-colors font-medium text-red-900 dark:text-red-200 flex items-center justify-between"
                  >
                    <span>{item.label}</span>
                    <span className="text-red-400 text-sm">&rarr;</span>
                  </button>
                ))}
              </div>
            </div>

            {/* General Health Prompts */}
            <div className="w-full space-y-2 text-left pt-2">
              <div className="text-xs font-bold text-gray-500 uppercase tracking-wider">
                Common Medical Questions
              </div>
              <div className="grid grid-cols-1 sm:grid-cols-3 gap-2">
                {generalQuestions.map((q, idx) => (
                  <button
                    key={idx}
                    type="button"
                    onClick={() => handleSend(undefined, q)}
                    className="p-2.5 text-xs text-left bg-slate-50 dark:bg-slate-800 hover:bg-slate-100 dark:hover:bg-slate-700/60 border border-gray-200 dark:border-slate-700 rounded-xl text-gray-700 dark:text-gray-300 transition-colors"
                  >
                    {q}
                  </button>
                ))}
              </div>
            </div>
          </div>
        ) : (
          <div className="space-y-4 max-w-3xl mx-auto">
            {messages.map((message, index) => {
              const isUser = message.role === "user";
              const isEmergency = message.content?.includes("CRITICAL MEDICAL EMERGENCY") || message.content?.includes("1122");

              return (
                <div
                  key={index}
                  className={`flex items-start gap-3 ${isUser ? "flex-row-reverse" : "flex-row"}`}
                >
                  <div
                    className={`w-8 h-8 rounded-xl flex items-center justify-center shrink-0 text-xs font-bold ${
                      isUser
                        ? "bg-[var(--color-primary-600)] text-white"
                        : isEmergency
                        ? "bg-red-600 text-white"
                        : "bg-sky-100 dark:bg-slate-800 text-[var(--color-primary-600)] border border-sky-200 dark:border-slate-700"
                    }`}
                  >
                    {isUser ? <User className="w-4 h-4" /> : <Bot className="w-4 h-4" />}
                  </div>

                  <div
                    className={`max-w-[85%] rounded-2xl p-4 text-sm leading-relaxed ${
                      isUser
                        ? "bg-[var(--color-primary-600)] text-white rounded-tr-none shadow-sm"
                        : isEmergency
                        ? "bg-red-50 dark:bg-red-950/40 text-red-950 dark:text-red-100 border border-red-300 dark:border-red-800 rounded-tl-none shadow-sm"
                        : "bg-slate-50 dark:bg-slate-800 text-gray-800 dark:text-gray-200 rounded-tl-none border border-gray-200 dark:border-slate-700 shadow-sm"
                    }`}
                  >
                    <div className="whitespace-pre-wrap">{message.content}</div>
                  </div>
                </div>
              );
            })}

            {isLoading && (
              <div className="flex items-start gap-3">
                <div className="w-8 h-8 rounded-xl bg-sky-100 dark:bg-slate-800 border border-sky-200 dark:border-slate-700 flex items-center justify-center text-[var(--color-primary-600)] shrink-0">
                  <Bot className="w-4 h-4" />
                </div>
                <div className="bg-slate-50 dark:bg-slate-800 rounded-2xl rounded-tl-none p-4 border border-gray-200 dark:border-slate-700">
                  <div className="flex items-center gap-2 text-sm text-gray-500">
                    <Loader2 className="w-4 h-4 animate-spin text-[var(--color-primary-600)]" />
                    <span>Evaluating health query against doctor clinical dataset...</span>
                  </div>
                </div>
              </div>
            )}
            <div ref={messagesEndRef} />
          </div>
        )}
      </div>

      {/* Input */}
      <div className="p-4 border-t border-gray-200 dark:border-slate-800 bg-white dark:bg-slate-900">
        <form onSubmit={handleSend} className="max-w-3xl mx-auto flex items-center gap-2">
          <input
            type="text"
            value={input}
            onChange={(e) => setInput(e.target.value)}
            placeholder="Ask about medical symptoms, conditions, or emergencies..."
            disabled={isLoading}
            className="flex-1 bg-slate-50 dark:bg-slate-800 border border-gray-200 dark:border-slate-700 rounded-xl px-4 py-3 text-sm text-gray-900 dark:text-white placeholder:text-gray-400 focus:outline-none focus:ring-2 focus:ring-[var(--color-primary-500)] disabled:opacity-50"
          />
          <Button
            type="submit"
            disabled={isLoading || !input.trim()}
            className="bg-[var(--color-primary-600)] hover:bg-blue-700 text-white px-5 py-3 rounded-xl flex items-center gap-2 h-auto"
          >
            <Send className="w-4 h-4" />
            <span className="hidden sm:inline">Send</span>
          </Button>
        </form>
        <p className="text-[11px] text-center text-gray-400 dark:text-gray-500 mt-2">
          Medically restricted domain guard active &bull; For diagnosis and prescriptions, consult a verified doctor.
        </p>
      </div>
    </div>
  );
}
