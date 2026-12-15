import { useEffect, useRef, useState } from 'react';
import { ArrowRight, Eye, EyeOff, HeartPulse, Mail, ShieldCheck } from 'lucide-react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import OtpInput from '../components/OtpInput.jsx';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';

const STEPS = [
  { key: 'email', label: 'Your email' },
  { key: 'code', label: 'Your code' },
  { key: 'password', label: 'New password' },
];

export default function ForgotPasswordPage() {
  const [searchParams] = useSearchParams();
  const linkedTicket = searchParams.get('ticket') || '';
  const linkedEmail = searchParams.get('email') || '';
  const [step, setStep] = useState(linkedTicket ? 'password' : 'email');
  const [email, setEmail] = useState(linkedEmail);
  const [code, setCode] = useState('');
  const [sentTo, setSentTo] = useState(linkedEmail);
  const [ticket, setTicket] = useState(linkedTicket);
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [message, setMessage] = useState('');
  const [error, setError] = useState('');
  const [busy, setBusy] = useState(false);
  const [showPassword, setShowPassword] = useState(false);
  const [focusEmail, setFocusEmail] = useState(false);
  const emailRef = useRef(null);
  const navigate = useNavigate();

  // The pinned line is the way back to the address: switch to step one, then
  // put the cursor in the field so "Change" is one action, not two.
  useEffect(() => {
    if (!focusEmail || step !== 'email') return;
    emailRef.current?.focus();
    emailRef.current?.select?.();
    setFocusEmail(false);
  }, [focusEmail, step]);

  function changeEmail() {
    setStep('email');
    setTicket('');
    setPassword('');
    setConfirm('');
    setCode('');
    setError('');
    setMessage('');
    setFocusEmail(true);
  }

  const codeComplete = code.length === 6;
  // On step one the address is the field itself, so an empty line reading
  // "no email yet" would just look broken; it appears once there is one.
  const hasAccountLine = Boolean(email.trim());
  const stepNumber = STEPS.findIndex((entry) => entry.key === step) + 1;

  async function requestCode() {
    if (!email.trim()) { setError('Enter the email address on your account.'); return false; }
    setError(''); setMessage(''); setBusy(true);
    try {
      const result = await authApi.requestPasswordReset({ email: email.trim() });
      setSentTo(email.trim());
      setMessage(result.message || 'If the verified account exists, a reset code will be sent.');
      return true;
    } catch (requestError) {
      setError(getApiError(requestError));
      return false;
    } finally { setBusy(false); }
  }

  async function sendCode(event) {
    event.preventDefault();
    // The "a code will be sent" note belongs to the moment of the request, not
    // to the screen where the code is already being typed.
    if (await requestCode()) { setCode(''); setMessage(''); setStep('code'); }
  }

  async function resendCode() {
    setCode('');
    await requestCode();
  }

  async function verifyCode(event) {
    event.preventDefault();
    if (!codeComplete) { setError('Enter all six digits of the code.'); return; }
    setError(''); setMessage(''); setBusy(true);
    try {
      const result = await authApi.verifyResetCode({ email: email.trim(), code });
      if (!result?.ticket) throw new Error('The server did not return a reset ticket.');
      setTicket(result.ticket);
      setStep('password');
      setMessage('');
    } catch (requestError) {
      setCode('');
      setError(getApiError(requestError));
    } finally { setBusy(false); }
  }

  async function savePassword(event) {
    event.preventDefault();
    if (password !== confirm) { setError('The passwords do not match.'); return; }
    setError(''); setMessage(''); setBusy(true);
    try {
      const result = await authApi.resetPassword({ ticket, newPassword: password, confirmPassword: confirm });
      setMessage(result?.message || 'Password changed. You can now sign in.');
      window.setTimeout(() => navigate('/login', { replace: true }), 1200);
    } catch (requestError) {
      setError(getApiError(requestError));
    } finally { setBusy(false); }
  }

  return <div className="register-page">
    <header className="register-header"><Link className="auth-brand auth-brand-dark" to="/login"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>MediCore<span className="brand-period">.</span></span></Link><span className="register-portal">ACCOUNT RECOVERY</span></header>
    <main className="register-card">
      <Link className="back-link" to="/login">← Back to sign in</Link>
      {hasAccountLine && <div className="reset-identity">
        <span className="reset-identity-mark" aria-hidden="true"><Mail size={16} /></span>
        <span className="reset-identity-text"><span>Resetting password for</span><strong>{email.trim()}</strong></span>
        {step !== 'email' && <button className="link-button" type="button" onClick={changeEmail}>Change</button>}
      </div>}
      <ol className="reset-steps" aria-label="Password reset progress">
        {STEPS.map((entry, index) => {
          const position = index + 1;
          const state = position < stepNumber ? 'reset-step reset-step-done' : position === stepNumber ? 'reset-step reset-step-active' : 'reset-step';
          return <li key={entry.key} className={state} aria-current={position === stepNumber ? 'step' : undefined}><span>{position}</span> {entry.label}</li>;
        })}
      </ol>

      {step === 'email' && <form className="auth-form" onSubmit={sendCode} noValidate>
        <div className="auth-heading register-heading"><div className="auth-step">STEP 1 OF 3</div><h1>Reset your password</h1><p>Enter the email on your account and we will send you a six-digit code.</p></div>
        <label className="field"><span>Email address</span><input ref={emailRef} id="reset-email" type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} required maxLength="254" /></label>
        {error && <div className="inline-error" role="alert">{error}</div>}
        <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Sending the code…' : <>Send code <ArrowRight size={17} /></>}</button>
      </form>}

      {step === 'code' && <form className="auth-form" onSubmit={verifyCode} noValidate>
        <div className="auth-heading register-heading"><div className="auth-step">STEP 2 OF 3</div><h1>Enter your code</h1><p>Type the six digits we sent you. The code expires in ten minutes.</p></div>
        <div className="field otp-field">
          <div className="field-row"><span>Reset code</span><button className="link-button" type="button" onClick={resendCode} disabled={busy}>Send a new code</button></div>
          <OtpInput value={code} onChange={setCode} disabled={busy} invalid={Boolean(error)} autoFocus label="Six-digit reset code" />
          <small>A code was sent to {sentTo || email.trim()}. It can only be used once.</small>
        </div>
        {error && <div className="inline-error" role="alert">{error}</div>}
        {message && <div className="auth-note" role="status"><ShieldCheck size={16} /><span>{message}</span></div>}
        <button className="button button-primary auth-submit" disabled={busy || !codeComplete}>{busy ? 'Checking the code…' : <>Verify code <ArrowRight size={17} /></>}</button>
      </form>}

      {step === 'password' && <form className="auth-form" onSubmit={savePassword} noValidate>
        <div className="auth-heading register-heading"><div className="auth-step">STEP 3 OF 3</div><h1>Choose a new password</h1><p>Your code is verified. Set the password for this account.</p></div>
        <div className="field"><label className="field-label" htmlFor="reset-password">New password</label><div className="password-input"><input id="reset-password" type={showPassword ? 'text' : 'password'} autoComplete="new-password" minLength="12" maxLength="128" value={password} onChange={(event) => setPassword(event.target.value)} required /><button className="icon-button" type="button" aria-label={showPassword ? 'Hide password' : 'Show password'} onClick={() => setShowPassword(!showPassword)}>{showPassword ? <EyeOff size={17} /> : <Eye size={17} />}</button></div><small>12–128 characters; include a letter and a number.</small></div>
        <label className="field"><span>Confirm new password</span><input type={showPassword ? 'text' : 'password'} autoComplete="new-password" maxLength="128" value={confirm} onChange={(event) => setConfirm(event.target.value)} required /></label>
        {error && <div className="inline-error" role="alert">{error}</div>}
        {message && <div className="auth-note" role="status"><ShieldCheck size={16} /><span>{message}</span></div>}
        <button className="button button-primary auth-submit" disabled={busy}>{busy ? 'Saving…' : <>Update password <ArrowRight size={17} /></>}</button>
      </form>}
    </main>
    <footer className="register-footer"><span>© MediCore</span><span>Reset codes expire in ten minutes</span></footer>
  </div>;
}
