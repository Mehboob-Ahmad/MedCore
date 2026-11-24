"use client";

import { useState, useEffect, useRef } from "react";
import { AiService, DoctorService } from "@medichp/api-client";
import { useAuth } from "@/contexts/AuthContext";
import { 
  Sparkles, 
  Send, 
  Loader2, 
  User, 
  Stethoscope, 
  ShieldCheck, 
  BookOpen, 
  AlertTriangle,
  Database,
  ArrowRight
} from "lucide-react";
import { Button, Card, CardContent } from "@medichp/ui";

interface Message {
  role: "user" | "model" | "assistant";
  content: string;
}

export default function DoctorAgentPage() {
  const { user } = useAuth();
  const [messages, setMessages] = useState<Message[]>([]);
  const [input, setInput] = useState("");
  const [isLoading, setIsLoading] = useState(false);
  const [isInitializing, setIsInitializing] = useState(true);
  const [doctorProfile, setDoctorProfile] = useState<any>(null);
  const messagesEndRef = useRef<HTMLDivElement>(null);

  useEffect(() => {
    loadInitialData();
  }, []);

  useEffect(() => {
    messagesEndRef.current?.scrollIntoView({ behavior: "smooth" });
  }, [messages, isLoading]);

  const loadInitialData = async () => {
    try {
      setIsInitializing(true);
      const [historyRes, profileRes] = await Promise.allSettled([
        AiService.getHistory(),
        DoctorService.getProfile()
      ]);

      if (historyRes.status === "fulfilled" && historyRes.value?.success && historyRes.value.data) {
        setMessages(historyRes.value.data);
      }

      if (profileRes.status === "fulfilled" && profileRes.value?.success && profileRes.value.data) {
        setDoctorProfile(profileRes.value.data);
      }
    } catch (e) {
      console.error("Failed to load doctor agent data", e);
    } finally {
      setIsInitializing(false);
    }
  };

  const handleSend = async (e?: React.FormEvent, customPrompt?: string) => {
    e?.preventDefault();
    const promptToSend = customPrompt || input;
    if (!promptToSend.trim() || isLoading) return;

    const userMessage: Message = { role: "user", content: promptToSend };
    setMessages((prev) => [...prev, userMessage]);
    setInput("");
    setIsLoading(true);

    try {
      const response = await AiService.ask(promptToSend);
      if (response?.success && response.data?.answer) {
        setMessages((prev) => [
          ...prev,
          { role: "model", content: response.data.answer }
        ]);
      } else {
        throw new Error(response?.message || "Failed to get AI response");
      }
    } catch (error: any) {
      console.error("Failed to get doctor AI response:", error);
      setMessages((prev) => [
        ...prev,
        { 
          role: "model", 
          content: "I apologize, but I encountered an error while processing your clinical query. Please verify your connection and try again." 
        }
      ]);
    } finally {
      setIsLoading(false);
    }
  };

  const specialization = doctorProfile?.specialization || doctorProfile?.Specialization || "General Practice";

  const clinicalPrompts = [
    "Differential diagnosis and diagnostic workup for acute chest pain",
    "Evidence-based pharmacology, drug interactions & dosage guidelines",
    "Emergency patient triage protocol and stabilization steps",
    "Cross-specialty clinical workup for comorbid hypertension and diabetes"
  ];

  return (
    <div className="flex flex-col h-[calc(100vh-140px)] bg-white dark:bg-slate-900 rounded-2xl shadow-sm border border-gray-200 dark:border-slate-800 overflow-hidden">
      {/* Header Banner */}
      <div className="p-4 sm:p-5 border-b border-gray-100 dark:border-slate-800 bg-gradient-to-r from-indigo-50/80 via-white to-sky-50/80 dark:from-slate-800/80 dark:via-slate-900 dark:to-slate-800/80 flex flex-col sm:flex-row sm:items-center justify-between gap-3">
        <div className="flex items-center space-x-3.5">
          <div className="bg-indigo-600 p-2.5 rounded-xl text-white shadow-sm shadow-indigo-200 dark:shadow-none">
            <Stethoscope className="w-6 h-6" />
          </div>
          <div>
            <div className="flex items-center gap-2 flex-wrap">
              <h1 className="font-bold text-gray-900 dark:text-white text-lg">Clinical AI Assistant</h1>
              <span className="px-2.5 py-0.5 rounded-full text-xs font-semibold bg-indigo-100 dark:bg-indigo-900/60 text-indigo-700 dark:text-indigo-300 border border-indigo-200 dark:border-indigo-800">
                Specialty: {specialization}
              </span>
              <span className="inline-flex items-center gap-1 text-[11px] font-medium text-emerald-700 dark:text-emerald-400 bg-emerald-50 dark:bg-emerald-950/40 px-2 py-0.5 rounded-full">
                <ShieldCheck className="w-3 h-3" /> Domain Restricted
              </span>
            </div>
            <p className="text-xs text-gray-500 dark:text-gray-400 mt-0.5">
              Restricted to {specialization} &amp; foundational clinical medicine &bull; Contributes to Patient Emergency Dataset
            </p>
          </div>
        </div>

        {/* Dataset badge */}
        <div className="flex items-center gap-2 px-3 py-1.5 rounded-lg bg-indigo-50 dark:bg-slate-800 border border-indigo-100 dark:border-slate-700 text-xs text-indigo-700 dark:text-indigo-300 self-start sm:self-auto">
          <Database className="w-3.5 h-3.5 text-indigo-500 shrink-0" />
          <span className="font-medium text-[11px]">Training Patient Emergency Agent</span>
        </div>
      </div>

      {/* Chat Area */}
      <div className="flex-1 overflow-y-auto p-4 sm:p-6 space-y-4">
        {isInitializing ? (
          <div className="flex flex-col justify-center items-center h-full gap-3">
            <Loader2 className="w-8 h-8 animate-spin text-indigo-600" />
            <p className="text-sm text-gray-500">Loading Clinical Assistant &amp; Knowledge Base...</p>
          </div>
        ) : messages.length === 0 ? (
          <div className="flex flex-col items-center justify-center h-full text-center max-w-xl mx-auto space-y-6 py-8">
            <div className="bg-indigo-50 dark:bg-slate-800 p-4 rounded-2xl ring-1 ring-indigo-100 dark:ring-slate-700">
              <Sparkles className="w-10 h-10 text-indigo-600 dark:text-indigo-400" />
            </div>

            <div className="space-y-2">
              <h2 className="text-xl font-bold text-gray-900 dark:text-white">
                Welcome, Dr. {user?.firstName} {user?.lastName}
              </h2>
              <p className="text-sm text-gray-600 dark:text-gray-300 leading-relaxed">
                Your agent is calibrated specifically for <strong>{specialization}</strong> with comprehensive diagnostic guidelines, pharmacology, and cross-specialty references. Non-medical queries are automatically filtered.
              </p>
            </div>

            <div className="w-full space-y-2 text-left pt-2">
              <p className="text-xs font-semibold text-gray-500 dark:text-gray-400 uppercase tracking-wider px-1">
                Suggested Clinical Prompts
              </p>
              <div className="grid grid-cols-1 sm:grid-cols-2 gap-2">
                {clinicalPrompts.map((prompt, idx) => (
                  <button
                    key={idx}
                    type="button"
                    onClick={() => handleSend(undefined, prompt)}
                    className="p-3 text-xs text-left bg-slate-50 dark:bg-slate-800 hover:bg-indigo-50/80 dark:hover:bg-slate-700/80 border border-gray-200 dark:border-slate-700 rounded-xl transition-all duration-150 flex items-center justify-between group"
                  >
                    <span className="text-gray-700 dark:text-gray-300 font-medium group-hover:text-indigo-600 dark:group-hover:text-indigo-400">
                      {prompt}
                    </span>
                    <ArrowRight className="w-3.5 h-3.5 text-gray-400 group-hover:text-indigo-600 shrink-0 ml-2" />
                  </button>
                ))}
              </div>
            </div>
          </div>
        ) : (
          <div className="space-y-4 max-w-4xl mx-auto">
            {messages.map((message, index) => {
              const isUser = message.role === "user";
              return (
                <div
                  key={index}
                  className={`flex items-start gap-3 ${isUser ? "flex-row-reverse" : "flex-row"}`}
                >
                  <div
                    className={`w-8 h-8 rounded-xl flex items-center justify-center shrink-0 text-xs font-bold ${
                      isUser
                        ? "bg-indigo-600 text-white"
                        : "bg-slate-100 dark:bg-slate-800 text-indigo-600 dark:text-indigo-400 border border-indigo-200 dark:border-slate-700"
                    }`}
                  >
                    {isUser ? <User className="w-4 h-4" /> : <Stethoscope className="w-4 h-4" />}
                  </div>

                  <div
                    className={`max-w-[85%] rounded-2xl p-4 text-sm leading-relaxed ${
                      isUser
                        ? "bg-indigo-600 text-white rounded-tr-none shadow-sm"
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
                <div className="w-8 h-8 rounded-xl bg-slate-100 dark:bg-slate-800 border border-indigo-200 dark:border-slate-700 flex items-center justify-center text-indigo-600 shrink-0">
                  <Stethoscope className="w-4 h-4" />
                </div>
                <div className="bg-slate-50 dark:bg-slate-800 rounded-2xl rounded-tl-none p-4 border border-gray-200 dark:border-slate-700">
                  <div className="flex items-center gap-2 text-sm text-gray-500">
                    <Loader2 className="w-4 h-4 animate-spin text-indigo-600" />
                    <span>Analyzing clinical query within {specialization}...</span>
                  </div>
                </div>
              </div>
            )}
            <div ref={messagesEndRef} />
          </div>
        )}
      </div>

      {/* Input Form */}
      <div className="p-4 border-t border-gray-200 dark:border-slate-800 bg-white dark:bg-slate-900">
        <form onSubmit={handleSend} className="max-w-4xl mx-auto flex items-center gap-2">
          <input
            type="text"
            value={input}
            onChange={(e) => setInput(e.target.value)}
            placeholder={`Ask a clinical question in ${specialization} or general medicine...`}
            disabled={isLoading}
            className="flex-1 bg-slate-50 dark:bg-slate-800 border border-gray-200 dark:border-slate-700 rounded-xl px-4 py-3 text-sm text-gray-900 dark:text-white placeholder:text-gray-400 focus:outline-none focus:ring-2 focus:ring-indigo-500 disabled:opacity-50"
          />
          <Button
            type="submit"
            disabled={isLoading || !input.trim()}
            className="bg-indigo-600 hover:bg-indigo-700 text-white px-5 py-3 rounded-xl flex items-center gap-2 h-auto"
          >
            <Send className="w-4 h-4" />
            <span className="hidden sm:inline">Send</span>
          </Button>
        </form>
        <p className="text-[11px] text-center text-gray-400 dark:text-gray-500 mt-2">
          Domain Guard: Strictly restricted to medical and clinical practice &bull; All conversations are encrypted and HIPAA-aligned.
        </p>
      </div>
    </div>
  );
}
