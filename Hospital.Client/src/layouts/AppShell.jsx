import { useEffect, useRef, useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { Activity, Bell, Building2, CalendarDays, ChevronDown, ClipboardPlus, FileHeart, HeartPulse, LayoutDashboard, LogOut, Menu, Pill, ScrollText, Stethoscope, UserRound, Users, X } from 'lucide-react';
import { useAuth } from '../context/AuthContext.jsx';

const navigation = [
  { to: '/dashboard', label: 'My schedule', icon: CalendarDays },
];
const patientNavigation = [
  { to: '/patient', label: 'My overview', icon: LayoutDashboard, end: true },
  { to: '/patient/profile', label: 'My profile', icon: UserRound },
  { to: '/patient/clinical-profile', label: 'Medical profile', icon: FileHeart },
  { to: '/patient/appointments', label: 'Appointments', icon: CalendarDays },
  { to: '/patient/book', label: 'Book appointment', icon: ClipboardPlus },
  { to: '/patient/history', label: 'Medical history', icon: FileHeart },
  { to: '/patient/prescriptions', label: 'Prescriptions', icon: Pill },
  { to: '/patient/labs', label: 'Lab results', icon: Activity },
  { to: '/patient/notifications', label: 'Notifications', icon: Bell },
];
const adminNavigation = [
  { to: '/admin/dashboard', label: 'Overview', icon: LayoutDashboard },
  { to: '/admin/doctors', label: 'Doctors', icon: Stethoscope },
  { to: '/admin/departments', label: 'Departments', icon: Building2 },
  { to: '/admin/specialties', label: 'Specialties', icon: Activity },
  { to: '/admin/patients', label: 'Patients', icon: Users },
  { to: '/admin/appointments', label: 'Appointments', icon: CalendarDays },
  { to: '/admin/audit-logs', label: 'Audit logs', icon: ScrollText },
];

const titles = {
  '/dashboard': ['My schedule', 'Appointments assigned to your clinician account.'],
  '/patient': ['My overview', 'Your care at a glance: appointments, prescriptions and results.'],
  '/patient/profile': ['My profile', 'Manage your personal and contact details.'],
  '/patient/clinical-profile': ['Medical profile', 'Clinical information recorded by your care team.'],
  '/patient/appointments': ['My appointments', 'Requests, upcoming visits and past appointments.'],
  '/patient/book': ['Book an appointment', 'Choose a doctor and request a time.'],
  '/patient/history': ['Medical history', 'Clinical entries from your care team.'],
  '/patient/prescriptions': ['My prescriptions', 'Medication instructions recorded by your doctor.'],
  '/patient/labs': ['Lab results', 'Laboratory results shared with you.'],
  '/patient/notifications': ['Notifications', 'Updates recorded by the hospital system.'],
  '/access-denied': ['Access denied', 'This account does not have permission to open that page.'],
  '/admin/dashboard': ['Overview', 'Operational metrics across the hospital.'],
  '/admin/doctors': ['Doctors', 'Clinician profiles, invitations and account status.'],
  '/admin/departments': ['Departments', 'Hospital units and their directory details.'],
  '/admin/specialties': ['Specialties', 'Clinical specialties and the departments they belong to.'],
  '/admin/patients': ['Patients', 'Patient accounts and contact information.'],
  '/admin/appointments': ['Appointments', 'Every appointment request, confirmation and cancellation.'],
  '/admin/audit-logs': ['Audit logs', 'Append-only record of administrative changes.'],
};

export default function AppShell() {
  const [mobileOpen, setMobileOpen] = useState(false);
  const [accountOpen, setAccountOpen] = useState(false);
  const accountRef = useRef(null);
  const { user, signOut } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [heading, subtitle] = titles[location.pathname] || ['Hospital workspace', 'Care operations at a glance.'];
  const initials = (user?.name || 'U').split(/\s+/).slice(0, 2).map((part) => part[0]).join('').toUpperCase();
  const role = String(user?.role || '').toLowerCase();
  const isDoctor = role === 'doctor';
  const isPatient = role === 'patient';
  const isAdmin = role === 'admin';
  const navItems = isAdmin ? adminNavigation : isDoctor ? navigation : patientNavigation;
  const sectionLabel = isAdmin ? 'Administration' : isDoctor ? 'Clinical workspace' : isPatient ? 'Patient services' : 'Workspace';
  const navLabel = isAdmin ? 'ADMINISTRATION' : isDoctor ? 'WORKSPACE' : 'PATIENT SERVICES';

  useEffect(() => { setMobileOpen(false); setAccountOpen(false); }, [location.pathname]);
  useEffect(() => {
    if (!accountOpen) return undefined;
    const close = (event) => { if (accountRef.current && !accountRef.current.contains(event.target)) setAccountOpen(false); };
    const escape = (event) => { if (event.key === 'Escape') setAccountOpen(false); };
    document.addEventListener('mousedown', close);
    document.addEventListener('keydown', escape);
    return () => { document.removeEventListener('mousedown', close); document.removeEventListener('keydown', escape); };
  }, [accountOpen]);

  function logout() {
    signOut();
    navigate('/login', { replace: true });
  }

  return <div className="app-shell">
    {mobileOpen && <button className="mobile-scrim" aria-label="Close navigation" onClick={() => setMobileOpen(false)} />}
    <aside className={`sidebar ${mobileOpen ? 'sidebar-open' : ''}`}>
      <div className="brand-lockup">
        <div className="brand-mark"><HeartPulse size={21} strokeWidth={2.3} /></div>
        <div><div className="brand-name">MediCore<span>.</span></div><div className="brand-caption">HOSPITAL CARE</div></div>
        <button className="icon-button sidebar-close" onClick={() => setMobileOpen(false)} aria-label="Close menu"><X size={18} /></button>
      </div>
      {(isDoctor || isPatient || isAdmin) && <><div className="nav-label">{navLabel}</div>
      <nav className="primary-nav" aria-label="Primary navigation">
        {navItems.map(({ to, label, icon: Icon, end }) => <NavLink
          to={to} end={end} key={to} onClick={() => setMobileOpen(false)}
          className={({ isActive }) => `nav-link ${isActive ? 'nav-link-active' : ''}`}
        ><Icon size={18} strokeWidth={1.9} /><span>{label}</span>{label === 'Care relationships' && <span className="nav-new">LIVE</span>}</NavLink>)}
      </nav></>}
      {!isDoctor && !isPatient && !isAdmin && <div className="sidebar-access-note"><ShieldLockIcon /><span>This account has no assigned role.</span></div>}
      <div className="sidebar-foot">
        <div className="sidebar-user">
          <div className="avatar avatar-sidebar">{initials}</div>
          <div className="sidebar-user-info"><strong>{user?.name || 'Signed-in account'}</strong><span>{user?.role || 'Unknown'} account</span></div>
          <button className="icon-button sidebar-logout" aria-label="Sign out" title="Sign out" onClick={logout}><LogOut size={16} /></button>
        </div>
      </div>
    </aside>

    <div className="main-column">
      <header className="topbar">
        <div className="topbar-left">
          <button className="icon-button mobile-menu" onClick={() => setMobileOpen(true)} aria-label="Open navigation"><Menu size={21} /></button>
          <nav className="breadcrumbs" aria-label="Breadcrumb"><span>{sectionLabel}</span><span className="crumb-divider">/</span><strong>{heading}</strong></nav>
        </div>
        <div className="topbar-right">
          <div className="secure-indicator"><span className="status-dot" /> Secure session</div>
          <div className="topbar-divider" />
          <div className="account-menu-wrap" ref={accountRef}>
            <button className="account-button" aria-haspopup="menu" aria-expanded={accountOpen} onClick={() => setAccountOpen((open) => !open)}>
              <span className="avatar">{initials}</span>
              <span className="account-button-copy"><strong>{user?.name || 'Account'}</strong><small>{user?.role || 'Unknown'}</small></span>
              <ChevronDown size={15} />
            </button>
            {accountOpen && <div className="account-menu" role="menu">
              <div className="account-menu-head"><strong>{user?.name || 'Account'}</strong><span>{user?.role || 'Unknown'} account</span></div>
              <button className="account-menu-item" role="menuitem" onClick={logout}><LogOut size={16} /> Sign out</button>
            </div>}
          </div>
        </div>
      </header>
      <main className="page-content">
        <div className="page-heading"><div><h1>{heading}</h1><p>{subtitle}</p></div>
          <div className="page-date">{new Intl.DateTimeFormat('en-GB', { weekday: 'short', day: 'numeric', month: 'short', year: 'numeric' }).format(new Date())}</div>
        </div>
        <Outlet />
        <footer className="page-footer"><span>MediCore hospital management system</span><span>Access follows your assigned role</span></footer>
      </main>
    </div>
  </div>;
}

function ShieldLockIcon() { return <span className="sidebar-lock">ROLE</span>; }
