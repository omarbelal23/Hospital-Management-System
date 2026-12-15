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
    verifyResetCode: vi.fn(),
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

  it('sends a reset-code request from step one and keeps the sent-note off the code screen', async () => {
    const user = userEvent.setup();
    authApi.requestPasswordReset.mockResolvedValue({ message: 'If the verified account exists, a reset code will be sent.' });
    renderRoute('/forgot-password', <ForgotPasswordPage />);
    expect(screen.queryAllByLabelText(/Digit \d of 6/)).toHaveLength(0);
    expect(screen.queryByText(/resetting password for/i)).not.toBeInTheDocument();
    await user.type(screen.getByLabelText('Email address'), 'person@example.test');
    await user.click(screen.getByRole('button', { name: /^send code$/i }));
    expect(authApi.requestPasswordReset).toHaveBeenCalledWith({ email: 'person@example.test' });
    expect(screen.getAllByLabelText(/Digit \d of 6/)).toHaveLength(6);
    expect(screen.getByText(/resetting password for/i)).toBeInTheDocument();
    expect(screen.queryByText(/reset code will be sent/i)).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: /send a new code/i }));
    expect(await screen.findByRole('status')).toHaveTextContent(/reset code will be sent/i);
  });

  it('verifies the code before showing the password step, and keeps the email static there', async () => {
    const user = userEvent.setup();
    authApi.requestPasswordReset.mockResolvedValue({ message: 'If the verified account exists, a reset code will be sent.' });
    authApi.verifyResetCode.mockResolvedValue({ succeeded: true, message: 'Code accepted.', ticket: 'ticket-123' });
    renderRoute('/forgot-password', <ForgotPasswordPage />);
    await user.type(screen.getByLabelText('Email address'), 'person@example.test');
    await user.click(screen.getByRole('button', { name: /^send code$/i }));
    const digits = screen.getAllByLabelText(/Digit \d of 6/);
    expect(digits).toHaveLength(6);
    await user.click(digits[0]);
    await user.paste('123456');
    await user.click(screen.getByRole('button', { name: /verify code/i }));
    expect(authApi.verifyResetCode).toHaveBeenCalledWith({ email: 'person@example.test', code: '123456' });
    expect(authApi.resetPassword).not.toHaveBeenCalled();
    expect(await screen.findByText('person@example.test')).toBeInTheDocument();
    expect(screen.queryByLabelText('Email address')).not.toBeInTheDocument();
  });

  it('keeps the user on the code step with an inline error when the code is rejected', async () => {
    const user = userEvent.setup();
    authApi.requestPasswordReset.mockResolvedValue({ message: 'If the verified account exists, a reset code will be sent.' });
    authApi.verifyResetCode.mockRejectedValue({ response: { status: 400, data: { message: 'The code is invalid, expired, or no longer usable.' } } });
    renderRoute('/forgot-password', <ForgotPasswordPage />);
    await user.type(screen.getByLabelText('Email address'), 'person@example.test');
    await user.click(screen.getByRole('button', { name: /^send code$/i }));
    await user.click(screen.getAllByLabelText(/Digit \d of 6/)[0]);
    await user.paste('000000');
    await user.click(screen.getByRole('button', { name: /verify code/i }));
    expect(await screen.findByRole('alert')).toHaveTextContent(/invalid, expired, or no longer usable/i);
    expect(screen.queryByLabelText('Email address')).not.toBeInTheDocument();
    expect(screen.getByText('person@example.test')).toBeInTheDocument();
    expect(screen.getByRole('button', { name: /send a new code/i })).toBeInTheDocument();
    expect(authApi.resetPassword).not.toHaveBeenCalled();
  });

  it('submits the new password with the verified ticket, not the code', async () => {
    const user = userEvent.setup();
    authApi.requestPasswordReset.mockResolvedValue({ message: 'sent' });
    authApi.verifyResetCode.mockResolvedValue({ succeeded: true, ticket: 'ticket-abc' });
    authApi.resetPassword.mockResolvedValue({ succeeded: true, message: 'Password updated. Sign in with the new password.' });
    renderRoute('/forgot-password', <ForgotPasswordPage />);
    await user.type(screen.getByLabelText('Email address'), 'person@example.test');
    await user.click(screen.getByRole('button', { name: /^send code$/i }));
    await user.click(screen.getAllByLabelText(/Digit \d of 6/)[0]);
    await user.paste('123456');
    await user.click(screen.getByRole('button', { name: /verify code/i }));
    await user.type(await screen.findByLabelText('New password'), 'NewSecure12345');
    await user.type(screen.getByLabelText('Confirm new password'), 'NewSecure12345');
    await user.click(screen.getByRole('button', { name: /update password/i }));
    expect(authApi.resetPassword).toHaveBeenCalledWith({ ticket: 'ticket-abc', newPassword: 'NewSecure12345', confirmPassword: 'NewSecure12345' });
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
