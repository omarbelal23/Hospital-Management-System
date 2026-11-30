import { useState } from 'react';
import { ArrowLeft, ArrowRight, Eye, EyeOff, HeartPulse, ShieldCheck } from 'lucide-react';
import { Link, useNavigate } from 'react-router-dom';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';

const initial = { fullName: '', email: '', phoneNumber: '', dateOfBirth: '', gender: '', address: '', emergencyContact: '', password: '', confirmPassword: '', acceptPrivacyPolicy: false };

export default function RegisterPage() {
  const [form, setForm] = useState(initial);
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const navigate = useNavigate();
  const change = (event) => setForm({ ...form, [event.target.name]: event.target.type === 'checkbox' ? event.target.checked : event.target.value });

  async function submit(event) {
    event.preventDefault(); setError('');
    if (form.password.length < 12 || !/[A-Za-z]/.test(form.password) || !/\d/.test(form.password)) { setError('Use at least 12 characters with a letter and a number.'); return; }
    if (form.password !== form.confirmPassword) { setError('The passwords do not match.'); return; }
    setBusy(true);
    try {
      await authApi.register(form);
      navigate(`/verify-email?email=${encodeURIComponent(form.email.trim())}`, { replace: true });
    } catch (requestError) {
      if (requestError.response?.status === 503) {
        navigate(`/verify-email?email=${encodeURIComponent(form.email.trim())}`, { replace: true, state: { notice: 'Your account was saved, but the email provider did not confirm delivery. Wait one minute, then use Resend code after email delivery is configured.' } });
      } else setError(getApiError(requestError));
    }
    finally { setBusy(false); }
  }

  return <div className="register-page"><header className="register-header"><Link className="auth-brand auth-brand-dark" to="/login"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>MediCore<span className="brand-period">.</span></span></Link><span className="register-portal">PATIENT REGISTRATION</span></header>
    <main className="register-card"><Link className="back-link" to="/login"><ArrowLeft size={15} /> Back to sign in</Link>
      <div className="auth-heading register-heading"><div className="auth-step">CREATE YOUR ACCOUNT</div><h1>Start with verified care</h1><p>We’ll email you a one-time code before activating your patient account.</p></div>
      <form className="auth-form" onSubmit={submit}>
        <label className="field"><span>Full name</span><input name="fullName" autoComplete="name" value={form.fullName} onChange={change} required minLength="2" maxLength="100" /></label>
        <label className="field"><span>Email address</span><input name="email" type="email" autoComplete="email" value={form.email} onChange={change} required maxLength="254" /></label>
        <label className="field"><span>Phone number</span><input name="phoneNumber" type="tel" autoComplete="tel" value={form.phoneNumber} onChange={change} required minLength="7" maxLength="30" /></label>
        <div className="portal-form-row">
          <label className="field"><span>Date of birth</span><input name="dateOfBirth" type="date" autoComplete="bday" value={form.dateOfBirth} onChange={change} required max={new Date().toISOString().slice(0, 10)} /></label>
          <label className="field"><span>Gender</span><select name="gender" value={form.gender} onChange={change} required><option value="">Select</option><option>Female</option><option>Male</option><option>Other</option><option>Prefer not to say</option></select></label>
        </div>
        <label className="field"><span>Address</span><input name="address" autoComplete="street-address" value={form.address} onChange={change} required minLength="4" maxLength="300" /></label>
        <label className="field"><span>Emergency contact</span><input name="emergencyContact" value={form.emergencyContact} onChange={change} required minLength="3" maxLength="150" placeholder="Name and phone number" /></label>
        <label className="field"><span>Password</span><div className="password-input"><input name="password" autoComplete="new-password" type={showPassword ? 'text' : 'password'} value={form.password} onChange={change} required minLength="12" maxLength="128" /><button className="icon-button" type="button" aria-label={showPassword ? 'Hide password' : 'Show password'} onClick={() => setShowPassword(!showPassword)}>{showPassword ? <EyeOff size={17} /> : <Eye size={17} />}</button></div><small>12–128 characters; include a letter and a number.</small></label>
        <label className="field"><span>Confirm password</span><input name="confirmPassword" autoComplete="new-password" type={showPassword ? 'text' : 'password'} value={form.confirmPassword} onChange={change} required maxLength="128" /></label>
        <label className="privacy-consent"><input name="acceptPrivacyPolicy" type="checkbox" checked={form.acceptPrivacyPolicy} onChange={change} required /><span>I accept the <Link to="/privacy" target="_blank">privacy policy</Link> for handling my patient account information.</span></label>
        {error && <div className="inline-error" role="alert">{error}</div>}
        <div className="role-notice"><ShieldCheck size={18} /><span>Patient accounts activate only after email verification. Clinical staff accounts are provisioned by hospital administrators.</span></div>
        <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Sending verification…' : <>Create patient account <ArrowRight size={17} /></>}</button>
      </form>
    </main><footer className="register-footer"><span>© MediCore</span><span>Secure patient registration</span></footer>
  </div>;
}
