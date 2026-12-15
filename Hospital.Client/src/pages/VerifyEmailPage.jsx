import { useState } from 'react';
import { ArrowRight, HeartPulse, ShieldCheck } from 'lucide-react';
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router-dom';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';

export default function VerifyEmailPage() {
  const [params] = useSearchParams();
  const [email, setEmail] = useState(params.get('email') || '');
  const [editingEmail, setEditingEmail] = useState(!params.get('email'));
  const [code, setCode] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const navigate = useNavigate();
  const location = useLocation();

  async function verify(event) {
    event.preventDefault(); setError(''); setBusy(true);
    try { const response = await authApi.verifyEmail({ email, code }); setMessage(response.message); setTimeout(() => navigate('/login', { replace: true }), 900); }
    catch (e) { setError(getApiError(e)); }
    finally { setBusy(false); }
  }
  async function resend() {
    setError(''); setMessage(''); setBusy(true);
    try { const response = await authApi.resendVerification({ email }); setMessage(response.message); }
    catch (e) { setError(getApiError(e)); }
    finally { setBusy(false); }
  }

  return <div className="register-page"><header className="register-header"><Link className="auth-brand auth-brand-dark" to="/login"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>MediCore<span className="brand-period">.</span></span></Link><span className="register-portal">EMAIL VERIFICATION</span></header>
    <main className="register-card"><div className="success-emblem"><ShieldCheck size={27} /></div><div className="auth-heading register-heading"><div className="auth-step">VERIFY YOUR EMAIL</div><h1>Check your inbox</h1><p>Enter the six-digit code we sent to your email. The code expires in ten minutes.</p></div>
      {location.state?.notice && <div className="inline-error" role="status">{location.state.notice}</div>}
      <form className="auth-form" onSubmit={verify}>{editingEmail ? <label className="field"><span>Email address</span><input type="email" autoComplete="email" value={email} onChange={(e) => setEmail(e.target.value)} required maxLength="254" /></label> : <div className="reset-account"><span>Code sent to</span><strong>{email}</strong><button type="button" className="link-button" onClick={() => setEditingEmail(true)}>Use a different email</button></div>}<label className="field"><span>Verification code</span><input inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength="6" value={code} onChange={(e) => setCode(e.target.value.replace(/\D/g, '').slice(0, 6))} required /></label>
        {error && <div className="inline-error" role="alert">{error}</div>}{message && <div className="auth-note" role="status">{message}</div>}
        <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Verifying…' : <>Verify email <ArrowRight size={17} /></>}</button>
      </form><div className="auth-switch">Didn’t receive a code? <button className="link-button" type="button" disabled={busy} onClick={resend}>Resend code</button></div>
    </main><footer className="register-footer"><span>© MediCore</span><span>Email codes are single-use</span></footer></div>;
}
