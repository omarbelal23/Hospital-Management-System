import { useEffect, useRef, useState } from 'react';
import { ArrowRight, Eye, EyeOff, HeartPulse, Mail, ShieldCheck } from 'lucide-react';
import { Link, useNavigate, useSearchParams } from 'react-router-dom';
import OtpInput from '../components/OtpInput.jsx';
import { authApi } from '../services/authApi.js';
import { getApiError } from '../services/http.js';

export default function ForgotPasswordPage() {
  const [searchParams] = useSearchParams();
  const linkedTicket = searchParams.get('ticket') || '';
  const [step, setStep] = useState(linkedTicket ? 'password' : 'code');
  const [email, setEmail] = useState(searchParams.get('email') || '');
  const [code, setCode] = useState('');
  const [sentTo, setSentTo] = useState(searchParams.get('email') || '');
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

  // The identity line is the way back to step one: switch step, then put the
  // cursor in the address field so "Change" is one action, not two.
  useEffect(() => {
    if (focusEmail && step === 'code') { emailRef.current?.focus(); emailRef.current?.select?.(); setFocusEmail(false); }
  }, [focusEmail, step]);

  function changeEmail() {
    if (step === 'password') { setStep('code'); setTicket(''); setPassword(''); setConfirm(''); setCode(''); setError(''); setMessage(''); }
    setFocusEmail(true);
  }

  const codeComplete = code.length === 6;

  async function sendCode(event) {
    event?.preventDefault();
    if (!email.trim()) { setError('Enter the email address on your account.'); return; }
    setError(''); setMessage(''); setBusy(true);
    try {
      const result = await authApi.requestPasswordReset({ email: email.trim() });
      setSentTo(email.trim());
      setMessage(result.message || 'If the verified account exists, a reset code will be sent.');
    } catch (requestError) {
      setError(getApiError(requestError));
    } finally { setBusy(false); }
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
      <div className="reset-identity">
        <span className="reset-identity-mark" aria-hidden="true"><Mail size={16} /></span>
        <span className="reset-identity-text"><span>Resetting password for</span><strong>{email.trim() || 'No account email yet'}</strong></span>
        <button className="link-button" type="button" onClick={changeEmail}>Change</button>
      </div>
      <ol className="reset-steps" aria-label="Password reset progress">
        <li className={step === 'code' ? 'reset-step reset-step-active' : 'reset-step reset-step-done'}><span>1</span> Verify your code</li>
        <li className={step === 'password' ? 'reset-step reset-step-active' : 'reset-step'}><span>2</span> Choose a new password</li>
      </ol>

      {step === 'code' && <form className="auth-form" onSubmit={verifyCode} noValidate>
        <div className="auth-heading register-heading"><div className="auth-step">STEP 1 OF 2</div><h1>Reset your password</h1><p>Enter your account email and the six-digit code we sent you. We check the code before anything is changed.</p></div>
        <label className="field"><span>Email address</span><input ref={emailRef} id="reset-email" type="email" autoComplete="email" value={email} onChange={(event) => setEmail(event.target.value)} required maxLength="254" /></label>
        <div className="field otp-field">
          <div className="field-row"><span>Reset code</span><button className="link-button" type="button" onClick={sendCode} disabled={busy}>{sentTo ? 'Send a new code' : 'Send code'}</button></div>
          <OtpInput value={code} onChange={setCode} disabled={busy} invalid={Boolean(error)} autoFocus={Boolean(sentTo)} label="Six-digit reset code" />
          <small>{sentTo ? `A code was sent to ${sentTo}. It expires in ten minutes.` : 'Send a code to the email on your account, then type the six digits here.'}</small>
        </div>
        {error && <div className="inline-error" role="alert">{error}</div>}
        {message && <div className="auth-note" role="status"><ShieldCheck size={16} /><span>{message}</span></div>}
        <button className="button button-primary auth-submit" disabled={busy || !codeComplete}>{busy ? 'Checking the code…' : <>Verify code <ArrowRight size={17} /></>}</button>
      </form>}

      {step === 'password' && <form className="auth-form" onSubmit={savePassword} noValidate>
        <div className="auth-heading register-heading"><div className="auth-step">STEP 2 OF 2</div><h1>Choose a new password</h1><p>Your code is verified. Set the password for this account.</p></div>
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
