import { useState } from 'react';
import { ArrowRight, Eye, EyeOff, HeartPulse } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';

export default function ForgotPasswordPage() {
  const [email, setEmail] = useState('');
  const [code, setCode] = useState('');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [requested, setRequested] = useState(false);
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const navigate = useNavigate();

  async function submit(event) {
    event.preventDefault(); setError(''); setMessage(''); setBusy(true);
    try {
      if (!requested) {
        const result = await authApi.requestPasswordReset({ email });
        setRequested(true); setMessage(result.message);
      } else {
        if (password !== confirm) throw new Error('The passwords do not match.');
        await authApi.resetPassword({ email, code, newPassword: password, confirmPassword: confirm });
        setMessage('Password changed. You can now sign in.');
        setTimeout(() => navigate('/login', { replace: true }), 900);
      }
    } catch (e) {
      if (!requested && e.response?.status === 503) { setRequested(true); setMessage('The account recovery request was saved, but email delivery is unavailable. Configure the email provider, wait one minute, then request a fresh code.'); }
      else setError(getApiError(e));
    }
    finally { setBusy(false); }
  }

  async function resend() {
    setError(''); setMessage(''); setBusy(true);
    try { const result = await authApi.requestPasswordReset({ email }); setMessage(result.message); }
    catch (e) { setError(getApiError(e)); }
    finally { setBusy(false); }
  }

  return <div className="register-page"><header className="register-header"><Link className="auth-brand auth-brand-dark" to="/login"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>MediCore<span className="brand-period">.</span></span></Link><span className="register-portal">ACCOUNT RECOVERY</span></header>
    <main className="register-card"><Link className="back-link" to="/login">← Back to sign in</Link><div className="auth-heading register-heading"><div className="auth-step">SECURE PASSWORD RESET</div><h1>{requested ? 'Choose a new password' : 'Reset your password'}</h1><p>{requested ? 'Enter the six-digit code sent to your verified email.' : 'We’ll send a reset code to your verified email address.'}</p></div>
      <form className="auth-form" onSubmit={submit}><label className="field"><span>Email address</span><input type="email" autoComplete="email" value={email} onChange={(e) => setEmail(e.target.value)} required maxLength="254" /></label>
        {requested && <><label className="field"><span>Reset code</span><input inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength="6" value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))} required /></label><label className="field"><span>New password</span><div className="password-input"><input type={showPassword ? 'text' : 'password'} autoComplete="new-password" minLength="12" maxLength="128" value={password} onChange={(e) => setPassword(e.target.value)} required /><button className="icon-button" type="button" aria-label={showPassword ? 'Hide password' : 'Show password'} onClick={() => setShowPassword(!showPassword)}>{showPassword ? <EyeOff size={17} /> : <Eye size={17} />}</button></div></label><label className="field"><span>Confirm new password</span><input type={showPassword ? 'text' : 'password'} autoComplete="new-password" maxLength="128" value={confirm} onChange={(e) => setConfirm(e.target.value)} required /></label></>}
        {error && <div className="inline-error" role="alert">{error}</div>}{message && <div className="auth-note" role="status">{message}</div>}
        <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Please wait…' : <>{requested ? 'Update password' : 'Send reset code'} <ArrowRight size={17} /></>}</button>
      </form>
      {requested && <div className="auth-switch">Need another code? <button className="link-button" type="button" disabled={busy} onClick={resend}>Send reset code again</button></div>}
    </main><footer className="register-footer"><span>© MediCore</span><span>Reset codes expire in ten minutes</span></footer></div>;
}
