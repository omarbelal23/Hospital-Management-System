import { http } from './http.js';

export const doctorPortalApi = {
  appointments: () => http.get('/doctor-portal/appointments').then((response) => response.data),
  availability: () => http.get('/doctor-portal/availability').then((response) => response.data),
  setAvailability: data => http.put('/doctor-portal/availability', data),
  addTimeOff: data => http.post('/doctor-portal/time-off', data),
  updateAppointmentStatus: (id, status) => http.patch(`/doctor-portal/appointments/${id}/status`, { status }),
  chart: patientId => http.get(`/doctor-portal/patients/${patientId}/chart`).then((response) => response.data),
  addPrescription: (patientId, data) => http.post(`/doctor-portal/patients/${patientId}/prescriptions`, data).then((response) => response.data),
  addLabResult: (patientId, formData) => http.post(`/doctor-portal/patients/${patientId}/lab-results`, formData, { headers: { 'Content-Type': 'multipart/form-data' } }).then((response) => response.data),
  addMedicalRecord: (patientId, data) => http.post(`/doctor-portal/patients/${patientId}/medical-history`, data).then((response) => response.data),
  addClinicalFact: (patientId, data) => http.post(`/doctor-portal/patients/${patientId}/clinical-facts`, data).then((response) => response.data),
  addVitalSign: (patientId, data) => http.post(`/doctor-portal/patients/${patientId}/vital-signs`, data).then((response) => response.data),
};
