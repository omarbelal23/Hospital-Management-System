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
};
