import { http } from './http.js';

export const patientPortalApi = {
  dashboard: () => http.get('/patient-portal/dashboard').then(r => r.data),
  profile: () => http.get('/patient-portal/profile').then(r => r.data),
  clinicalProfile: () => http.get('/patient-portal/clinical-profile').then(r => r.data),
  createProfile: data => http.post('/patient-portal/profile', data).then(r => r.data),
  updateProfile: data => http.put('/patient-portal/profile', data).then(r => r.data),
  doctors: search => http.get('/patient-portal/doctors', { params: { search } }).then(r => r.data),
  availableSlots: (doctorId, date) => http.get(`/patient-portal/doctors/${doctorId}/available-slots`, { params: { date } }).then(r => r.data),
  appointments: () => http.get('/patient-portal/appointments').then(r => r.data),
  book: data => http.post('/patient-portal/appointments', data).then(r => r.data),
  cancel: id => http.delete(`/patient-portal/appointments/${id}`),
  history: () => http.get('/patient-portal/medical-history').then(r => r.data),
  prescriptions: () => http.get('/patient-portal/prescriptions').then(r => r.data),
  labs: () => http.get('/patient-portal/lab-results').then(r => r.data),
  notifications: () => http.get('/patient-portal/notifications').then(r => r.data),
  markRead: id => http.patch(`/patient-portal/notifications/${id}/read`),
  downloadLab: id => http.get(`/patient-portal/lab-results/${id}/download`, { responseType: 'blob' }),
};
