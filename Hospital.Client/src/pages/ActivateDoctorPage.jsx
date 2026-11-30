import { useState } from 'react';
import { ArrowRight, Eye, EyeOff, HeartPulse } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';

export default function ActivateDoctorPage() {
  const [form, setForm] = useState({ email: '', code: '', password: '', confirmPassword: '' }); const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [show, setShow] = useState(false); const navigate = useNavigate();
  async function submit(e) { e.preventDefault(); setError(''); if (form.password !== form.confirmPassword) { setError('The passwords do not match.'); return; } setBusy(true);
    try { await authApi.activateDoctor(form); navigate('/login', { replace: true, state: { notice: 'Doctor account activated. Sign in with your email and new password.' } }); }
    catch (requestError) { setError(getApiError(requestError)); } finally { setBusy(false); }
  }
  return <div className="register-page"><header className="register-header"><Link className="auth-brand auth-brand-dark" to="/login"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>MediCore<span className="brand-period">.</span></span></Link><span className="register-portal">DOCTOR ACCOUNT SETUP</span></header><main className="register-card"><div className="auth-heading register-heading"><div className="auth-step">SECURE INVITATION</div><h1>Activate your account</h1><p>Enter the invitation code and choose your password. The code expires after 24 hours.</p></div>
    <form className="auth-form" onSubmit={submit}><label className="field"><span>Email</span><input type="email" autoComplete="email" required maxLength="254" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} /></label><label className="field"><span>Invitation code</span><input inputMode="numeric" autoComplete="one-time-code" pattern="[0-9]{6}" maxLength="6" required value={form.code} onChange={(e) => setForm({ ...form, code: e.target.value.replace(/\D/g, '').slice(0, 6) })} /></label>
      <label className="field"><span>Password</span><div className="password-input"><input type={show ? 'text' : 'password'} autoComplete="new-password" minLength="12" maxLength="128" required value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} /><button type="button" className="icon-button" aria-label={show ? 'Hide password' : 'Show password'} onClick={() => setShow(!show)}>{show ? <EyeOff size={17} /> : <Eye size={17} />}</button></div><small>At least 12 characters, including a letter and a number.</small></label><label className="field"><span>Confirm password</span><input type={show ? 'text' : 'password'} autoComplete="new-password" maxLength="128" required value={form.confirmPassword} onChange={(e) => setForm({ ...form, confirmPassword: e.target.value })} /></label>
      {error && <div className="inline-error" role="alert">{error}</div>}<button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Activating…' : <>Activate account <ArrowRight size={17} /></>}</button></form></main><footer className="register-footer"><span>© MediCore</span><span>Secure account activation</span></footer></div>;
}
