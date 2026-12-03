import axios from 'axios';

// Base URL configuration - dynamically resolve between environment, proxy or cloud fallback
const getApiBaseUrl = () => {
  if (typeof process !== 'undefined' && process.env.NEXT_PUBLIC_API_URL) {
    return process.env.NEXT_PUBLIC_API_URL;
  }
  if (typeof window !== 'undefined') {
    return '/api/v1';
  }
  return 'https://medichp.onrender.com/api/v1';
};

const API_BASE_URL = getApiBaseUrl();

export const apiClient = axios.create({
  baseURL: API_BASE_URL,
  withCredentials: true,
  headers: {
    'Content-Type': 'application/json',
  },
});

let refreshPromise: Promise<string | null> | null = null;

async function tryRefreshSession(): Promise<string | null> {
  if (typeof window === 'undefined') return null;
  if (!refreshPromise) {
    const storedRefresh =
      localStorage.getItem('medichp_refresh_token') ||
      sessionStorage.getItem('medichp_refresh_token');

    refreshPromise = apiClient
      .post('/auth/refresh', storedRefresh ? { refreshToken: storedRefresh } : {})
      .then((res) => {
        const access = res.data?.data?.accessToken as string | undefined;
        const refresh = res.data?.data?.refreshToken as string | undefined;
        if (access) {
          if (localStorage.getItem('medichp_refresh_token') || localStorage.getItem('medichp_token')) {
            localStorage.setItem('medichp_token', access);
            if (refresh) localStorage.setItem('medichp_refresh_token', refresh);
          } else {
            sessionStorage.setItem('medichp_token', access);
            if (refresh) sessionStorage.setItem('medichp_refresh_token', refresh);
          }
          return access;
        }
        return null;
      })
      .catch(() => null)
      .finally(() => {
        refreshPromise = null;
      });
  }
  return refreshPromise;
}

function clearClientTokens() {
  if (typeof window === 'undefined') return;
  localStorage.removeItem('medichp_token');
  localStorage.removeItem('medichp_refresh_token');
  sessionStorage.removeItem('medichp_token');
  sessionStorage.removeItem('medichp_refresh_token');
}

// Interceptor to attach the JWT token to every request (HttpOnly cookies are also sent automatically via withCredentials)
apiClient.interceptors.request.use(
  (config) => {
    if (typeof window !== 'undefined') {
      const token = localStorage.getItem('medichp_token') || sessionStorage.getItem('medichp_token');
      if (token && config.headers) {
        config.headers.Authorization = `Bearer ${token}`;
      }
    }
    return config;
  },
  (error) => Promise.reject(error)
);

// Interceptor to handle responses, silent refresh via HttpOnly cookie, and standardised error messages
apiClient.interceptors.response.use(
  (response) => response,
  async (error) => {
    const originalRequest = error.config;
    if (error.response) {
      const url = originalRequest?.url || '';
      const isAuthEndpoint =
        url.includes('/auth/login') ||
        url.includes('/auth/refresh') ||
        url.includes('/auth/logout') ||
        url.includes('/auth/register');

      if (error.response.status === 401 && originalRequest && !originalRequest._retry && !isAuthEndpoint) {
        originalRequest._retry = true;
        const newAccess = await tryRefreshSession();
        if (newAccess) {
          originalRequest.headers = originalRequest.headers || {};
          originalRequest.headers.Authorization = `Bearer ${newAccess}`;
          return apiClient(originalRequest);
        }

        clearClientTokens();
        if (typeof window !== 'undefined') {
          const p = window.location.pathname;
          const isProtectedPath =
            p.startsWith('/admin') ||
            p.startsWith('/doctor') ||
            p.startsWith('/patient') ||
            p.startsWith('/book');
          if (isProtectedPath) {
            window.location.href = '/login';
          }
        }
      }

      if (error.response.status === 403) {
        // Handle 403 Forbidden without logging the user out.
        // We throw an explicit error message. A global error boundary or component can catch it,
        // or we can redirect to a generic unauthorized page.
        if (typeof window !== 'undefined' && window.location.pathname.includes('/admin')) {
             // If they are not an admin but trying to access admin, redirect out
             window.location.href = '/';
        }
        return Promise.reject(new Error("Access Denied: You do not have permission to view this resource."));
      }
      
      const data = error.response.data;
      if (data && data.message) {
        // Backend returned a structured error message
        let errorMessage = data.message;
        if (data.errors && Array.isArray(data.errors) && data.errors.length > 0) {
           errorMessage += ": " + data.errors.map((e: any) => e.errorMessage || e).join(", ");
        }
        return Promise.reject(new Error(errorMessage));
      }
      
      if (error.response.status >= 500) {
        return Promise.reject(new Error("A server error occurred. Please try again later."));
      }
    }
    return Promise.reject(error);
  }
);

// Auth Service Endpoints
export const AuthService = {
  login: async (data: any) => {
    const response = await apiClient.post('/auth/login', data);
    return response.data;
  },
  registerPatient: async (data: any) => {
    const response = await apiClient.post('/auth/register/patient', data);
    return response.data;
  },
  registerDoctor: async (data: any) => {
    const response = await apiClient.post('/auth/register/doctor', data);
    return response.data;
  },
  getProfile: async () => {
    const response = await apiClient.get('/auth/me');
    return response.data;
  },
  inviteAdmin: async (data: { email: string; firstName: string; lastName: string; phoneNumber: string }) => {
    const response = await apiClient.post('/auth/invite-admin', data);
    return response.data;
  },
  changePassword: async (data: any) => {
    const response = await apiClient.post('/auth/change-password', data);
    return response.data;
  },
  forgotPassword: async (data: { email: string }) => {
    const response = await apiClient.post('/auth/forgot-password', data);
    return response.data;
  },
  resetPassword: async (data: any) => {
    const response = await apiClient.post('/auth/reset-password', data);
    return response.data;
  },
  refresh: async () => {
    const refreshToken =
      typeof window !== 'undefined'
        ? localStorage.getItem('medichp_refresh_token') || sessionStorage.getItem('medichp_refresh_token')
        : null;
    const response = await apiClient.post('/auth/refresh', refreshToken ? { refreshToken } : {});
    return response.data;
  },
  logout: async () => {
    if (typeof window !== 'undefined') {
      const refreshToken =
        localStorage.getItem('medichp_refresh_token') || sessionStorage.getItem('medichp_refresh_token');
      try {
        await apiClient.post('/auth/logout', refreshToken ? { refreshToken } : {});
      } catch (e) {
        console.error("Logout API failed", e);
      }
      clearClientTokens();
    }
  },
  uploadFile: async (file: File, purpose: string = "General") => {
    const formData = new FormData();
    formData.append("file", file);
    formData.append("purpose", purpose);
    const response = await apiClient.post('/files/upload', formData, {
      headers: {
        'Content-Type': 'multipart/form-data'
      }
    });
    return response.data;
  },
  verifyEmail: async (data: { email: string; otpCode: string }) => {
    const response = await apiClient.post('/auth/verify-email', data);
    return response.data;
  },
  resendVerification: async (data: { email: string }) => {
    const response = await apiClient.post('/auth/resend-verification', data);
    return response.data;
  }
};

export const PublicService = {
  submitDemoRequest: async (data: any) => {
    const response = await apiClient.post('/public/demo-requests', data);
    return response.data;
  }
};

// Chat Service Endpoints
export const ChatService = {
  getConversations: async () => {
    const response = await apiClient.get('/chat/conversations');
    return response.data;
  },
  getMessages: async (conversationId: string) => {
    const response = await apiClient.get(`/chat/conversations/${conversationId}/messages`);
    return response.data;
  },
  sendMessage: async (conversationId: string, data: { content?: string; messageType: string; attachmentId?: string }) => {
    const response = await apiClient.post(`/chat/conversations/${conversationId}/messages`, data);
    return response.data;
  },
  startConversation: async (targetUserId: string) => {
    const response = await apiClient.post(`/chat/conversations`, { targetUserId });
    return response.data;
  },
  markAsRead: async (conversationId: string) => {
    const response = await apiClient.post(`/chat/conversations/${conversationId}/read`);
    return response.data;
  },
  uploadChatMedia: async (file: File) => {
    const formData = new FormData();
    formData.append("file", file);
    const response = await apiClient.post('/chat/attachments', formData, {
      headers: {
        'Content-Type': 'multipart/form-data'
      }
    });
    return response.data;
  }
};

// Patient Service Endpoints
export const PatientService = {
  getAppointments: async (filter?: string, status?: string) => {
    const params = new URLSearchParams();
    if (filter) params.append('filter', filter);
    if (status) params.append('status', status);
    const response = await apiClient.get(`/appointments/patient?${params.toString()}`);
    return response.data;
  },
  getProfile: async () => {
    const response = await apiClient.get('/patients/profile');
    return response.data;
  },
  updateProfile: async (data: any) => {
    const response = await apiClient.patch('/patients/profile', data);
    return response.data;
  },
  // Future implementation for stats/messages if backend adds them explicitly
  getDashboardStats: async () => {
    // Placeholder until backend implements /patients/dashboard-stats
    return { success: true, data: { upcomingAppointments: 0, newMessages: 0, unreadNotifications: 0 } };
  },
  getMessages: async () => {
    // Placeholder until backend implements /chat/threads
    return { success: true, data: [] };
  },
  getReports: async () => {
    const response = await apiClient.get('/patients/reports');
    return response.data;
  },
  addAllergy: async (data: any) => {
    const response = await apiClient.post('/patients/allergies', data);
    return response.data;
  },
  updateAllergy: async (id: string, data: any) => {
    const response = await apiClient.put(`/patients/allergies/${id}`, data);
    return response.data;
  },
  deleteAllergy: async (id: string) => {
    const response = await apiClient.delete(`/patients/allergies/${id}`);
    return response.data;
  }
};

export const SystemService = {
  getCities: async () => {
    const response = await apiClient.get('/system/cities');
    return response.data;
  },
};

export const AiService = {
  getHistory: async () => {
    const response = await apiClient.get('/ai/history');
    return response.data;
  },
  ask: async (prompt: string) => {
    const response = await apiClient.post('/ai/ask', { prompt });
    return response.data;
  }
};

export const DoctorService = {
  searchDoctors: async (searchTerm?: string, specialty?: string, gender?: string, cityIds?: string[]) => {
    const params = new URLSearchParams();
    if (searchTerm) params.append('searchTerm', searchTerm);
    if (specialty) params.append('specialty', specialty);
    if (gender) params.append('gender', gender);
    if (cityIds && cityIds.length > 0) {
      cityIds.forEach(id => params.append('cityIds', id));
    }
    
    const response = await apiClient.get(`/doctors/search?${params.toString()}`);
    return response.data;
  },
  getProfile: async () => {
    const response = await apiClient.get('/doctors/profile');
    return response.data;
  },
  updateProfile: async (data: any) => {
    const response = await apiClient.patch('/doctors/profile', data);
    return response.data;
  },
  completeProfile: async (data: any) => {
    const response = await apiClient.put('/doctors/profile/complete', data);
    return response.data;
  },
  getAppointments: async (filter?: string, status?: string, dateFrom?: string) => {
    const params = new URLSearchParams();
    if (filter) params.append('filter', filter);
    if (status) params.append('status', status);
    if (dateFrom) params.append('dateFrom', dateFrom);
    const response = await apiClient.get(`/appointments/doctor?${params.toString()}`);
    return response.data;
  },
  getDashboardStats: async () => {
    const response = await apiClient.get('/doctors/dashboard');
    return response.data;
  },
  getMessages: async () => {
    // Placeholder until backend implements /chat/threads
    return { success: true, data: [] };
  },
  getPatientClinicalSummary: async (patientId: string) => {
    const response = await apiClient.get(`/patients/${patientId}/clinical-summary`);
    return response.data;
  },
  getPatients: async () => {
    const response = await apiClient.get('/doctors/patients');
    return response.data;
  },
  addPatient: async (data: any) => {
    const response = await apiClient.post('/doctors/patients', data);
    return response.data;
  },
  getDoctor: async (id: string) => {
    const response = await apiClient.get(`/doctors/${id}`);
    return response.data;
  },
  getAvailableSlots: async (id: string, date: string) => {
    const response = await apiClient.get(`/doctors/${id}/slots?date=${date}`);
    return response.data;
  },
};

export const ConsultationService = {
  getPatientHistory: async (patientId: string) => {
    const response = await apiClient.get(`/consultations/patient/${patientId}`);
    return response.data;
  },
  getDetails: async (id: string) => {
    const response = await apiClient.get(`/consultations/${id}`);
    return response.data;
  },
  create: async (data: any) => {
    const response = await apiClient.post('/consultations', data);
    return response.data;
  },
  saveDraft: async (id: string, data: any) => {
    const response = await apiClient.put(`/consultations/${id}/draft`, data);
    return response.data;
  },
  savePrescription: async (id: string, data: any) => {
    const response = await apiClient.put(`/consultations/${id}/prescription`, data);
    return response.data;
  },
  finalize: async (id: string) => {
    const response = await apiClient.post(`/consultations/${id}/finalize`);
    return response.data;
  },
  addAddendum: async (id: string, content: string, reason: string = 'Clinical Amendment') => {
    const response = await apiClient.post(`/consultations/${id}/addenda`, { content, reason });
    return response.data;
  },
  deleteDraft: async (id: string) => {
    const response = await apiClient.delete(`/consultations/${id}`);
    return response.data;
  },
  getAudit: async (id: string) => {
    const response = await apiClient.get(`/consultations/${id}/audit`);
    return response.data;
  },
};

export const AdminService = {
  getStats: async () => {
    const response = await apiClient.get('/admin/stats');
    return response.data;
  },
  getSpecialties: async () => {
    const response = await apiClient.get('/system/specialties');
    return response.data;
  },
  getUsers: async () => {
    const response = await apiClient.get('/admin/users?pageSize=200');
    return response.data;
  },
  toggleUserStatus: async (id: string, isActive: boolean, reason?: string | null) => {
    const response = await apiClient.post(`/admin/users/${id}/toggle-status`, {
      isActive,
      accountStatus: isActive ? 0 : 1,
      reason
    });
    return response.data;
  },
  getDemoRequests: async () => {
    const response = await apiClient.get('/admin/demo-requests');
    return response.data;
  },
  updateDemoRequestStatus: async (id: string, data: { status: number; notes?: string }) => {
    const response = await apiClient.post(`/admin/demo-requests/${id}/status`, data);
    return response.data;
  },
  createDoctorFromDemo: async (id: string) => {
    const response = await apiClient.post(`/admin/demo-requests/${id}/create-doctor`);
    return response.data;
  },
  getLogs: async (params?: { level?: string; search?: string; limit?: number }) => {
    const query = new URLSearchParams();
    if (params?.level) query.append('level', params.level);
    if (params?.search) query.append('search', params.search);
    if (params?.limit) query.append('limit', params.limit.toString());
    const response = await apiClient.get(`/admin/logs?${query.toString()}`);
    return response.data;
  },
  clearLogs: async () => {
    const response = await apiClient.delete('/admin/logs');
    return response.data;
  }
};

