import { ArrowLeft, HeartPulse } from 'lucide-react';
import { Link } from 'react-router-dom';

export default function PrivacyPage() {
  return <div className="register-page"><header className="register-header"><Link className="auth-brand auth-brand-dark" to="/login"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>MediCore<span className="brand-period">.</span></span></Link><span className="register-portal">PATIENT ACCOUNT PRIVACY</span></header>
    <main className="register-card"><Link className="back-link" to="/register"><ArrowLeft size={15} /> Return to registration</Link><div className="auth-heading register-heading"><div className="auth-step">DATA USE SUMMARY</div><h1>Your information and care</h1><p>This application collects the details shown on the patient registration form to create and secure your patient account.</p></div>
      <div className="privacy-copy"><h2>Information collected</h2><p>Your name, email address, phone number, date of birth, gender, address, emergency contact, and password hash are stored for account setup and patient services. Passwords and email verification codes are not stored in readable form.</p><h2>Email verification</h2><p>A one-time code is sent to verify control of your email address. Codes expire after ten minutes, are limited to five attempts, and are stored as password hashes.</p><h2>Access and support</h2><p>Patient information is available to the signed-in patient account and authorized hospital staff under the application's access controls. Contact your hospital administrator for questions about your account information or retention.</p></div>
    </main><footer className="register-footer"><span>© MediCore</span><span>Patient account information</span></footer></div>;
}
