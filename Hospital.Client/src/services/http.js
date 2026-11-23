import axios from 'axios';

export const TOKEN_KEY = 'hospital.accessToken';

export const http = axios.create({
  baseURL: import.meta.env.VITE_API_BASE_URL || '/api',
  headers: { 'Content-Type': 'application/json' },
  timeout: 20000,
});

http.interceptors.request.use((config) => {
  const token = sessionStorage.getItem(TOKEN_KEY);
  if (token) config.headers.Authorization = `Bearer ${token}`;
  return config;
});

http.interceptors.response.use(
  (response) => response,
  (error) => {
    if (error.response?.status === 401 && !error.config?.skipSessionReset) {
      sessionStorage.removeItem(TOKEN_KEY);
      window.dispatchEvent(new Event('hospital:unauthorized'));
    }
    if (error.response?.status === 403) window.dispatchEvent(new Event('hospital:forbidden'));
    return Promise.reject(error);
  },
);

export function getApiError(error) {
  const body = error?.response?.data;
  if (body?.errors) {
    return Object.values(body.errors).flat().filter(Boolean).join(' ');
  }
  return body?.detail || body?.message || body?.title || error?.message || 'Something went wrong. Please try again.';
}
