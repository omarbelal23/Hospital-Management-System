import { afterEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import ForgotPasswordPage from '../../src/pages/ForgotPasswordPage.jsx';
import VerifyEmailPage from '../../src/pages/VerifyEmailPage.jsx';
import { authApi } from '../../src/services/authApi.js';

vi.mock('../../src/services/authApi.js', () => ({
  authApi: {
    requestPasswordReset: vi.fn(),
    resetPassword: vi.fn(),
    verifyEmail: vi.fn(),
    resendVerification: vi.fn(),
  },
}));

function renderRoute(path, element) {
  return render(<MemoryRouter initialEntries={[path]}><Routes><Route path="*" element={element} /></Routes></MemoryRouter>);
}

describe('MediCore email workflows', () => {
  afterEach(() => { cleanup(); vi.clearAllMocks(); });

  it('prefills password reset email from the secure email link route', () => {
    renderRoute('/forgot-password?email=person%40example.test', <ForgotPasswordPage />);
    expect(screen.getByLabelText('Email address')).toHaveValue('person@example.test');
  });

  it('sends a reset-code request from the email reset page', async () => {
    const user = userEvent.setup();
    authApi.requestPasswordReset.mockResolvedValue({ message: 'If the verified account exists, a reset code will be sent.' });
    renderRoute('/forgot-password', <ForgotPasswordPage />);
    await user.type(screen.getByLabelText('Email address'), 'person@example.test');
    await user.click(screen.getByRole('button', { name: /send reset code/i }));
    expect(authApi.requestPasswordReset).toHaveBeenCalledWith({ email: 'person@example.test' });
    expect(await screen.findByRole('status')).toHaveTextContent(/reset code will be sent/i);
  });

  it('submits a one-time verification code from the verification route', async () => {
    const user = userEvent.setup();
    authApi.verifyEmail.mockResolvedValue({ message: 'Email verified. You can now sign in.' });
    renderRoute('/verify-email?email=person%40example.test', <VerifyEmailPage />);
    await user.type(screen.getByLabelText('Verification code'), '123456');
    await user.click(screen.getByRole('button', { name: /verify email/i }));
    expect(authApi.verifyEmail).toHaveBeenCalledWith({ email: 'person@example.test', code: '123456' });
  });
});
