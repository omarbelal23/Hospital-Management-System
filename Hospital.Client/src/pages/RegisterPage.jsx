import { useState } from 'react';
import { ArrowLeft, ArrowRight, HeartPulse, ShieldCheck } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';

export default function RegisterPage() {
  const [form, setForm] = useState({ username: '', password: '', confirm: '' });
  const [error, setError] = useState('');
  const [success, setSuccess] = useState(false);
  const [busy, setBusy] = useState(false);
  const navigate = useNavigate();

  async function submit(event) {
    event.preventDefault(); setError('');
    if (!/^[\p{L}\p{N}._-]{3,50}$/u.test(form.username)) { setError('اسم المستخدم من 3 إلى 50 حرفًا، ويقبل الحروف العربية أو اللاتينية والأرقام والنقطة أو _ أو -. بدون مسافات.'); return; }
    if (form.password.length < 12 || form.password.length > 128) { setError('Password must be between 12 and 128 characters.'); return; }
    if (form.password !== form.confirm) { setError('The passwords do not match.'); return; }
    setBusy(true);
    try { await authApi.register({ username: form.username, password: form.password }); setSuccess(true); }
    catch (requestError) { setError(requestError.response?.status === 409 ? 'That username is already registered.' : getApiError(requestError)); }
    finally { setBusy(false); }
  }

  return <div className="register-page"><header className="register-header"><Link className="auth-brand auth-brand-dark" to="/login"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>Northstar<span className="brand-period">.</span></span></Link><span className="register-portal">HOSPITAL STAFF PORTAL</span></header>
    <main className="register-card">
      <Link className="back-link" to="/login"><ArrowLeft size={15} /> Back to sign in</Link>
      {!success ? <>
        <div className="auth-heading register-heading"><div className="auth-step">CREATE ACCOUNT</div><h1>Join your care team</h1><p>Register using the account details approved by your hospital.</p></div>
        <form className="auth-form" onSubmit={submit}>
          <label className="field"><span>Username</span><input autoComplete="username" autoFocus value={form.username} onChange={(e) => setForm({ ...form, username: e.target.value })} required minLength="3" maxLength="50" placeholder="مثال: محمد_عمر أو omar.dev" /><small>3–50 characters · حروف عربية أو لاتينية وأرقام و . _ - فقط، بدون مسافات.</small></label>
          <label className="field"><span>Password</span><input autoComplete="new-password" type="password" value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} required minLength="12" maxLength="128" placeholder="At least 12 characters" /></label>
          <label className="field"><span>Confirm password</span><input autoComplete="new-password" type="password" value={form.confirm} onChange={(e) => setForm({ ...form, confirm: e.target.value })} required maxLength="128" placeholder="Re-enter your password" /></label>
          {error && <div className="inline-error" role="alert">{error}</div>}
          <div className="role-notice"><ShieldCheck size={18} /><span>New registrations receive the <strong>Patient</strong> role. Patient and doctor management requires a Doctor account provisioned by your administrator.</span></div>
          <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Creating account…' : <>Create account <ArrowRight size={17} /></>}</button>
        </form>
      </> : <div className="register-success"><div className="success-emblem"><ShieldCheck size={27} /></div><div className="auth-step">ACCOUNT CREATED</div><h1>You’re registered</h1><p>The API created your account. Sign in to continue; access to management features depends on your assigned role.</p><button className="button button-primary auth-submit" onClick={() => navigate('/login', { replace: true })}>Continue to sign in <ArrowRight size={17} /></button></div>}
    </main><footer className="register-footer"><span>© Northstar Health Systems</span><span>Secure account registration</span></footer>
  </div>;
}
