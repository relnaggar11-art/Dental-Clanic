import axios, { AxiosError, InternalAxiosRequestConfig } from 'axios';
import type { AuthResponse } from '../types/api';

const STORAGE_KEY = 'dcms_auth_session';

export function loadStoredSession(): AuthResponse | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    return raw ? (JSON.parse(raw) as AuthResponse) : null;
  } catch {
    return null;
  }
}

export function saveStoredSession(session: AuthResponse | null): void {
  if (!session) {
    localStorage.removeItem(STORAGE_KEY);
  } else {
    localStorage.setItem(STORAGE_KEY, JSON.stringify(session));
  }
}

export function extractErrorMessage(err: unknown): string {
  if (axios.isAxiosError(err)) {
    const data = err.response?.data as { detail?: string; title?: string; errors?: Record<string, string[]> } | undefined;
    if (data?.errors) {
      const messages = Object.values(data.errors).flat();
      if (messages.length > 0) return messages.join(' ');
    }
    if (data?.detail) return data.detail;
    if (data?.title) return data.title;
    return err.message;
  }
  return err instanceof Error ? err.message : 'An unexpected error occurred.';
}

const baseURL = import.meta.env.VITE_API_BASE_URL ?? '';

export const http = axios.create({
  baseURL,
  headers: { 'Content-Type': 'application/json' }
});

http.interceptors.request.use((config: InternalAxiosRequestConfig) => {
  const session = loadStoredSession();
  if (session?.accessToken) {
    config.headers.Authorization = `Bearer ${session.accessToken}`;
  }
  return config;
});

let refreshPromise: Promise<string | null> | null = null;

http.interceptors.response.use(
  (response) => response,
  async (error: AxiosError) => {
    const original = error.config as (InternalAxiosRequestConfig & { _retry?: boolean }) | undefined;
    if (error.response?.status === 401 && original && !original._retry && !original.url?.includes('/api/auth/')) {
      original._retry = true;
      const current = loadStoredSession();
      if (!current?.refreshToken) {
        saveStoredSession(null);
        return Promise.reject(error);
      }

      if (!refreshPromise) {
        refreshPromise = axios
          .post<AuthResponse>(`${baseURL}/api/auth/refresh-token`, { refreshToken: current.refreshToken })
          .then((res) => {
            saveStoredSession(res.data);
            return res.data.accessToken;
          })
          .catch(() => {
            saveStoredSession(null);
            return null;
          })
          .finally(() => {
            refreshPromise = null;
          });
      }

      const newToken = await refreshPromise;
      if (newToken) {
        original.headers.Authorization = `Bearer ${newToken}`;
        return http(original);
      }
    }
    return Promise.reject(error);
  }
);
