import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter } from 'react-router-dom';
import AdminDoctorsPage from '../../src/pages/admin/AdminDoctorsPage.jsx';
import { ToastProvider } from '../../src/context/ToastContext.jsx';
import { adminApi } from '../../src/services/adminApi.js';

vi.mock('../../src/services/adminApi.js', () => ({ adminApi: {
  departments: vi.fn(), specialties: vi.fn(), doctors: vi.fn(), createDoctor: vi.fn(), updateDoctor: vi.fn(), setDoctorActive: vi.fn(), resendDoctorInvitation: vi.fn(),
} }));

const page = items => ({ items, pageNumber: 1, pageSize: 20, totalCount: items.length });

describe('Admin doctor creation form', () => {
  beforeEach(() => {
    vi.clearAllMocks();
    adminApi.departments.mockResolvedValue(page([{ id: 4, name: 'Cardiology' }]));
    adminApi.specialties.mockResolvedValue(page([{ id: 9, name: 'Cardiology', departmentId: 4 }]));
    adminApi.doctors.mockResolvedValue(page([]));
    adminApi.createDoctor.mockResolvedValue({ invitationSent: true });
  });
  afterEach(() => cleanup());

  it('submits the doctor profile and department/specialty assignment through the API client', async () => {
    const user = userEvent.setup();
    render(<ToastProvider><MemoryRouter><AdminDoctorsPage /></MemoryRouter></ToastProvider>);
    await user.click(await screen.findByRole('button', { name: /add doctor/i }));
    await user.type(screen.getByLabelText('Full name'), 'Dr. Sample Clinician');
    await user.type(screen.getByLabelText('Email'), 'doctor@example.test');
    await user.type(screen.getByLabelText('Phone'), '+1-202-555-0111');
    await user.type(screen.getByLabelText('Medical license number'), 'DEMO-1234');
    await user.selectOptions(screen.getByLabelText('Department'), '4');
    await user.selectOptions(screen.getByLabelText('Specialty'), '9');
    await user.type(screen.getByLabelText('Qualifications'), 'MD, Board Certified');
    await user.click(screen.getByRole('button', { name: /create and invite doctor/i }));
    await waitFor(() => expect(adminApi.createDoctor).toHaveBeenCalledWith(expect.objectContaining({
      fullName: 'Dr. Sample Clinician', email: 'doctor@example.test', departmentId: 4, specialtyId: 9,
    })));
  }, 15_000);
});
