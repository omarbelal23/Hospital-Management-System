import { http } from './http.js';

const root = '/admin';
export const adminApi = {
  async overview(signal) { return (await http.get(`${root}/dashboard`, { signal })).data; },
  async doctors(params = {}, signal) { return (await http.get(`${root}/doctors`, { params, signal })).data; },
  async doctor(id, signal) { return (await http.get(`${root}/doctors/${id}`, { signal })).data; },
  async createDoctor(payload) { return (await http.post(`${root}/doctors`, payload)).data; },
  async updateDoctor(id, payload) { return http.put(`${root}/doctors/${id}`, payload); },
  async setDoctorActive(id, isActive) { return http.patch(`${root}/doctors/${id}/status`, { isActive }); },
  async resendDoctorInvitation(id) { return http.post(`${root}/doctors/${id}/resend-invitation`); },
  async departments(params = {}, signal) { return (await http.get(`${root}/departments`, { params, signal })).data; },
  async createDepartment(payload) { return (await http.post(`${root}/departments`, payload)).data; },
  async updateDepartment(id, payload) { return http.put(`${root}/departments/${id}`, payload); },
  async setDepartmentActive(id, isActive) { return http.patch(`${root}/departments/${id}/status`, { isActive }); },
  async specialties(params = {}, signal) { return (await http.get(`${root}/specialties`, { params, signal })).data; },
  async createSpecialty(payload) { return (await http.post(`${root}/specialties`, payload)).data; },
  async updateSpecialty(id, payload) { return http.put(`${root}/specialties/${id}`, payload); },
  async setSpecialtyActive(id, isActive) { return http.patch(`${root}/specialties/${id}/status`, { isActive }); },
  async patients(params = {}, signal) { return (await http.get(`${root}/patients`, { params, signal })).data; },
  async patient(id, signal) { return (await http.get(`${root}/patients/${id}`, { signal })).data; },
  async setPatientActive(id, isActive) { return http.patch(`${root}/patients/${id}/status`, { isActive }); },
  async appointments(params = {}, signal) { return (await http.get(`${root}/appointments`, { params, signal })).data; },
  async cancelAppointment(id, reason) { return http.post(`${root}/appointments/${id}/cancel`, { reason }); },
  async auditLogs(params = {}, signal) { return (await http.get(`${root}/audit-logs`, { params, signal })).data; },
};
