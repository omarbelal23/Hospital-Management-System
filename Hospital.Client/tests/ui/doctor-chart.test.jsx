import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import DoctorWorkspacePage from '../../src/pages/DoctorWorkspacePage.jsx';
import { ToastProvider } from '../../src/context/ToastContext.jsx';
import { doctorPortalApi } from '../../src/services/doctorPortalApi.js';

vi.mock('../../src/services/doctorPortalApi.js', () => ({ doctorPortalApi: {
  appointments: vi.fn(), availability: vi.fn(), setAvailability: vi.fn(), addTimeOff: vi.fn(),
  updateAppointmentStatus: vi.fn(), chart: vi.fn(), addPrescription: vi.fn(), addLabResult: vi.fn(), addMedicalRecord: vi.fn(),
} }));

const chart = {
  patientId: 5, name: 'Mona Adel', age: 34, gender: 'Female', bloodType: 'A+', phoneNumber: '+20 100 111 2233',
  medicalHistory: [{ id: 1, recordType: 'Visit', description: 'Follow-up', diagnosis: 'Hypertension', recordedAt: '2026-12-01T09:00:00Z', doctorName: 'Dr. Aya Hassan' }],
  prescriptions: [{ id: 2, medication: 'Amlodipine', dosage: '5 mg', frequency: 'Once daily', duration: '30 days', prescribedAt: '2026-12-01T09:00:00Z', doctorName: 'Dr. Aya Hassan' }],
  labResults: [], clinicalFacts: [], vitalSigns: [],
};

describe('Doctor patient chart', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    doctorPortalApi.availability.mockResolvedValue([]);
    doctorPortalApi.appointments.mockResolvedValue([{ id: 9, patientId: 5, patientName: 'Mona Adel', startsAt: '2026-12-21T07:00:00Z', status: 'Completed', reason: 'Follow-up' }]);
    doctorPortalApi.chart.mockResolvedValue(chart);
    doctorPortalApi.addPrescription.mockResolvedValue({});
  });
  afterEach(() => cleanup());

  it('opens the chart and records a prescription through the doctor portal API', async () => {
    const user = userEvent.setup();
    render(<ToastProvider><MemoryRouter><DoctorWorkspacePage /></MemoryRouter></ToastProvider>);

    expect(await screen.findByText('21 Dec 2026, 09:00')).toBeTruthy(); // Cairo time, not UTC
    await user.click(screen.getByRole('button', { name: /open chart/i }));

    expect(await screen.findByText('Patient chart · Mona Adel')).toBeTruthy();
    expect(await screen.findByText('Amlodipine')).toBeTruthy();

    await user.click(screen.getByRole('button', { name: /add prescription/i }));
    await user.type(screen.getByLabelText('Medication'), 'Metformin');
    await user.type(screen.getByLabelText('Dosage'), '500 mg');
    await user.type(screen.getByLabelText('Frequency'), 'Twice daily');
    await user.type(screen.getByLabelText('Duration'), '60 days');
    await user.click(screen.getByRole('button', { name: /save prescription/i }));

    await waitFor(() => expect(doctorPortalApi.addPrescription).toHaveBeenCalledWith(5, {
      medication: 'Metformin', dosage: '500 mg', frequency: 'Twice daily', duration: '60 days',
    }));
  }, 20_000);
});
