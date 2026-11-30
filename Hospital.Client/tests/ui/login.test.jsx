import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { cleanup, render, screen } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { MemoryRouter, Route, Routes } from 'react-router-dom';
import { AuthProvider } from '../../src/context/AuthContext.jsx';
import LoginPage from '../../src/pages/LoginPage.jsx';
import { authApi } from '../../src/services/authApi.js';

vi.mock('../../src/services/authApi.js', () => ({ authApi: { login: vi.fn() } }));

function renderLogin() {
  return render(<AuthProvider><MemoryRouter initialEntries={['/login']}><Routes><Route path="/login" element={<LoginPage />} /></Routes></MemoryRouter></AuthProvider>);
}

describe('MediCore login form', () => {
  beforeEach(() => { sessionStorage.clear(); });
  afterEach(() => cleanup());

  it('shows and hides the entered password without clearing it', async () => {
    const user = userEvent.setup();
    renderLogin();
    const password = screen.getByLabelText('Password');
    await user.type(password, 'DemoPassword123!');
    expect(password).toHaveAttribute('type', 'password');
    await user.click(screen.getByRole('button', { name: 'Show password' }));
    expect(password).toHaveAttribute('type', 'text');
    expect(password).toHaveValue('DemoPassword123!');
    await user.click(screen.getByRole('button', { name: 'Hide password' }));
    expect(password).toHaveAttribute('type', 'password');
    expect(password).toHaveValue('DemoPassword123!');
  });

  it('shows a readable authentication error and releases the loading state', async () => {
    const user = userEvent.setup();
    authApi.login.mockRejectedValueOnce({ response: { status: 401 } });
    renderLogin();
    await user.type(screen.getByLabelText('Email'), 'person@example.test');
    await user.type(screen.getByLabelText('Password'), 'Incorrect123!');
    await user.click(screen.getByRole('button', { name: /sign in/i }));
    expect(await screen.findByRole('alert')).toHaveTextContent(/email or password/i);
    expect(screen.getByRole('button', { name: /sign in/i })).toBeEnabled();
  });
});
