import { Link } from 'react-router-dom';
import { ArrowLeft, HeartPulse } from 'lucide-react';

export default function NotFoundPage() {
  return <main className="not-found"><Link className="auth-brand auth-brand-dark" to="/"><span className="auth-brand-mark"><HeartPulse size={22} /></span><span>Northstar<span className="brand-period">.</span></span></Link><div className="not-found-code">404</div><h1>We couldn’t find that page.</h1><p>The address may have changed, or the page is no longer available.</p><Link className="button button-primary" to="/"><ArrowLeft size={16} /> Return to workspace</Link></main>;
}
