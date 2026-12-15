import { useState } from 'react';
import { ArrowRight, Eye, EyeOff, HeartPulse, ShieldCheck } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';
import { useAuth } from '../context/AuthContext.jsx';
import { roleLandingPath } from '../utils/roleRouting.js';

export default function LoginPage() {
  const [form, setForm] = useState({ email: '', password: '' });
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const { signIn } = useAuth();
  const navigate = useNavigate();

  async function submit(event) {
    event.preventDefault();
    setBusy(true); setError('');
    try {
      const response = await authApi.login(form);
      if (!response?.accessToken) throw new Error('The API response did not include an access token.');
      const user = signIn(response.accessToken);
      navigate(roleLandingPath(user.role), { replace: true });
    } catch (requestError) {
      setError(requestError.response?.status === 401 ? 'The email or password was not recognized, or email verification is still pending.' : getApiError(requestError));
    } finally { setBusy(false); }
  }

  return <div className="auth-page">
    <section className="auth-showcase">
      <div className="auth-orbit orbit-one" /><div className="auth-orbit orbit-two" />
      <Link className="auth-brand" to="/login"><span className="auth-brand-mark"><HeartPulse size={23} /></span><span>MediCore<span className="brand-period">.</span></span></Link>
      <div className="showcase-copy">
        <div className="showcase-kicker"><span /> CLINICAL OPERATIONS PLATFORM</div>
        <h1>Care teams,<br />on the same page.</h1>
        <p>Appointments, patient records and results in one workspace, for administrators, doctors and patients.</p>
        <div className="showcase-preview" aria-hidden="true">
          <div className="preview-window">
            <div className="preview-bar"><span /><span /><span /></div>
            <div className="preview-body">
              <div className="preview-head"><span className="preview-title">Today’s clinic</span><span className="preview-pill">Cairo time</span></div>
              <div className="preview-rows">
                <div className="preview-row"><span className="preview-avatar">SH</span><div><strong>Dr. Salma Hassan</strong><small>Cardiology · 09:30</small></div><span className="preview-tag preview-tag-ok">Confirmed</span></div>
                <div className="preview-row"><span className="preview-avatar">MA</span><div><strong>Mohamed Adel</strong><small>Dermatology · 10:00</small></div><span className="preview-tag preview-tag-wait">Pending</span></div>
                <div className="preview-row"><span className="preview-avatar">NK</span><div><strong>Nour Khaled</strong><small>Pediatrics · 10:30</small></div><span className="preview-tag preview-tag-ok">Confirmed</span></div>
              </div>
              <div className="preview-foot"><span>3 appointments today</span><span>Updated just now</span></div>
            </div>
          </div>
        </div>
        <div className="showcase-points"><div><span className="showcase-check"><ShieldCheck size={17} /></span><span><strong>Secure by design</strong><small>Access follows the role your hospital assigned.</small></span></div><div><span className="showcase-check"><HeartPulse size={17} /></span><span><strong>Connected care</strong><small>Patient and provider records, in one place.</small></span></div></div>
      </div>
      <div className="showcase-footer"><span>BUILT FOR HEALTHCARE TEAMS</span><span>© MediCore</span></div>
    </section>
    <section className="auth-panel"><div className="auth-form-wrap">
      <div className="auth-mobile-mark"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>MediCore<span className="brand-period">.</span></span></div>
      <div className="auth-heading"><div className="auth-step">STAFF PORTAL <span>·</span> SECURE SIGN IN</div><h2>Welcome back</h2><p>Enter your account details to continue.</p></div>
      <form className="auth-form" onSubmit={submit}>
        <label className="field"><span>Email</span><input autoFocus autoComplete="username" type="email" value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} required maxLength="254" placeholder="you@example.com" /></label>
        <div className="field"><div className="field-row"><label className="field-label" htmlFor="login-password">Password</label><Link className="field-inline-link" to="/forgot-password">Forgot password?</Link></div><div className="password-input"><input id="login-password" autoComplete="current-password" type={showPassword ? 'text' : 'password'} value={form.password} onChange={(e) => setForm({ ...form, password: e.target.value })} required maxLength="128" placeholder="Enter your password" /><button className="icon-button" type="button" aria-label={showPassword ? 'Hide password' : 'Show password'} aria-pressed={showPassword} aria-controls="login-password" onClick={() => setShowPassword(!showPassword)}>{showPassword ? <EyeOff size={17} /> : <Eye size={17} />}</button></div></div>
        {error && <div className="inline-error" role="alert">{error}</div>}
        <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Signing in…' : <>Sign in <ArrowRight size={17} /></>}</button>
      </form>
      <div className="auth-switch">Need an account? <Link to="/register">Register with your hospital <ArrowRight size={14} /></Link></div>
      {form.email && <div className="auth-switch">Already registered? <Link to={`/verify-email?email=${encodeURIComponent(form.email)}`}>Verify or resend your email code</Link></div>}
      <div className="auth-note"><ShieldCheck size={16} /><span>Access to patient and doctor records requires the Doctor role.</span></div>
    </div><div className="auth-panel-footer">Protected hospital access <span>·</span> API-verified permissions</div></section>
  </div>;
}
