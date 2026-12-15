import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import PatientPortalPage from '../../src/pages/PatientPortalPage.jsx';
import { patientPortalApi } from '../../src/services/patientPortalApi.js';

vi.mock('../../src/services/patientPortalApi.js', () => ({ patientPortalApi: {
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
