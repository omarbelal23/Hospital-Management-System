import { http } from './http.js';

export const authApi = {
  async login(credentials) {
    const { data } = await http.post('/User/login', credentials, { skipSessionReset: true });
    return data;
  },
  async register(details) {
    const { data } = await http.post('/User/register', details, { skipSessionReset: true });
    return data;
  },
  async verifyEmail(details) {
    const { data } = await http.post('/User/verify-email', details, { skipSessionReset: true });
    return data;
  },
  async resendVerification(details) {
    const { data } = await http.post('/User/resend-verification', details, { skipSessionReset: true });
    return data;
  },
  async requestPasswordReset(details) {
    const { data } = await http.post('/User/forgot-password', details, { skipSessionReset: true });
    return data;
  },
  async verifyResetCode(details) {
    const { data } = await http.post('/User/forgot-password/verify', details, { skipSessionReset: true });
    return data;
  },
  async resetPassword(details) {
    const { data } = await http.post('/User/reset-password', details, { skipSessionReset: true });
    return data;
  },
  async activateDoctor(details) {
    const { data } = await http.post('/User/activate-doctor', details, { skipSessionReset: true });
    return data;
  },
};
