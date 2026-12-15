import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import PatientPortalPage from '../../src/pages/PatientPortalPage.jsx';
import { patientPortalApi } from '../../src/services/patientPortalApi.js';

vi.mock('../../src/services/patientPortalApi.js', () => ({ patientPortalApi: {
  dashboard: vi.fn(), profile: vi.fn(), appointments: vi.fn(), history: vi.fn(),
  prescriptions: vi.fn(), labs: vi.fn(), notifications: vi.fn(),
  clinicalProfile: vi.fn(), doctors: vi.fn(), availableSlots: vi.fn(), book: vi.fn(),
} }));

function renderPatient(path, section) {
  return render(<MemoryRouter initialEntries={[path]}><Routes><Route path={path} element={<PatientPortalPage section={section} />} /></Routes></MemoryRouter>);
}

describe('patient medical profile and booking', () => {
  beforeEach(() => vi.clearAllMocks());
  afterEach(() => cleanup());

  it('renders clinical history and vital signs returned by the API', async () => {
    patientPortalApi.clinicalProfile.mockResolvedValue({ patientId: 1, bloodType: 'O+', facts: [
      { id: 1, kind: 'Allergy', name: 'Latex', details: 'Synthetic test fact', recordedAtUtc: '2030-01-01T10:00:00Z', doctorName: 'Morgan' },
    ], vitalSigns: [{ id: 1, pulseBpm: 72, systolicMmHg: 118, diastolicMmHg: 76, recordedAtUtc: '2030-01-01T10:00:00Z', doctorName: 'Morgan' }] });
    renderPatient('/patient/clinical-profile', 'clinical-profile');
    expect(await screen.findByText('O+')).toBeInTheDocument();
    expect(screen.getByText('Latex')).toBeInTheDocument();
    expect(screen.getByText(/72 bpm/)).toBeInTheDocument();
  });

  it('never renders a section with the previous section\'s payload', async () => {
    // Navigating between portal routes re-renders the same component with a new
    // section before the fetch for it resolves. The booking form used to receive
    // the dashboard object and crash on doctors.map, blanking the whole app.
    patientPortalApi.dashboard.mockResolvedValue({ profile: { name: 'Nour Khaled', age: 34, gender: 'Female' }, upcomingAppointments: [], previousAppointments: [], prescriptions: [], medicalRecords: [], labResults: [], notifications: [] });
    patientPortalApi.doctors.mockResolvedValue([{ id: 7, name: 'Dr. Morgan', specialty: 'Cardiology' }]);
    const { rerender } = render(<MemoryRouter><PatientPortalPage section="home" /></MemoryRouter>);
    expect(await screen.findByText('Nour Khaled')).toBeInTheDocument();
    rerender(<MemoryRouter><PatientPortalPage section="book" /></MemoryRouter>);
    expect(await screen.findByLabelText('Doctor / specialty')).toBeInTheDocument();
    rerender(<MemoryRouter><PatientPortalPage section="home" /></MemoryRouter>);
    expect(await screen.findByText('Nour Khaled')).toBeInTheDocument();
  });

  it('shows an error state instead of crashing when the doctor list fails', async () => {
    patientPortalApi.doctors.mockRejectedValue({ response: { status: 500, data: { detail: 'Doctors are unavailable.' } } });
    renderPatient('/patient/book', 'book');
    expect(await screen.findByText('Doctors are unavailable.')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument();
  });

  it('prints the doctor title once when the stored name already carries it', async () => {
    patientPortalApi.prescriptions.mockResolvedValue([
      { id: 1, medication: 'Atorvastatin', dosage: '20 mg', frequency: 'Once daily', duration: '90 days', prescribedAt: '2030-01-01T10:00:00Z', doctorName: 'Dr. Morgan' },
      { id: 2, medication: 'Bisoprolol', dosage: '2.5 mg', frequency: 'Once daily', duration: '30 days', prescribedAt: '2030-01-01T10:00:00Z', doctorName: 'Morgan' },
    ]);
    renderPatient('/patient/prescriptions', 'prescriptions');
    await screen.findByText('Atorvastatin');
    expect(screen.queryByText(/Dr\.\s*Dr\./)).not.toBeInTheDocument();
    expect(screen.getAllByText(/Dr\. Morgan/).length).toBe(2);
  });

  it('offers a clear empty state when no doctor can be booked', async () => {
    patientPortalApi.doctors.mockResolvedValue([]);
    renderPatient('/patient/book', 'book');
    expect(await screen.findByText('No doctors to book with yet')).toBeInTheDocument();
  });

  it('requests and submits a real available slot from the booking workflow', async () => {
    const user = userEvent.setup();
    const startsAtUtc = new Date(Date.now() + 10 * 86400000).toISOString();
    patientPortalApi.doctors.mockResolvedValue([{ id: 7, name: 'Dr. Morgan', specialty: 'Cardiology' }]);
    patientPortalApi.availableSlots.mockResolvedValue([{ startsAtUtc }]);
    patientPortalApi.book.mockResolvedValue({ id: 88 });
    renderPatient('/patient/book', 'book');
    await user.selectOptions(await screen.findByLabelText('Doctor / specialty'), '7');
    const day = new Date(startsAtUtc).toISOString().slice(0, 10);
    await user.type(screen.getByLabelText('Date'), day);
    await waitFor(() => expect(patientPortalApi.availableSlots).toHaveBeenCalledWith('7', day));
    await user.selectOptions(await screen.findByLabelText('Available appointment time (Cairo time (Africa/Cairo))'), startsAtUtc);
    await user.click(screen.getByRole('button', { name: 'Request appointment' }));
    await waitFor(() => expect(patientPortalApi.book).toHaveBeenCalledWith(expect.objectContaining({ doctorId: 7, startsAt: startsAtUtc })));
  });
});
