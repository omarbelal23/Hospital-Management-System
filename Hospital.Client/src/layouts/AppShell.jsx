import { useState } from 'react';
import { NavLink, Outlet, useLocation, useNavigate } from 'react-router-dom';
import { Activity, ArrowUpRight, Bell, Building2, CalendarDays, ClipboardPlus, FileHeart, HeartPulse, LayoutDashboard, LogOut, Menu, Pill, ScrollText, Stethoscope, UserRound, Users, X } from 'lucide-react';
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
  '/patient': ['My overview', 'Your personal care information from the hospital API.'],
  '/patient/profile': ['My profile', 'Manage your permitted personal and contact details.'],
  '/patient/clinical-profile': ['Medical profile', 'Clinical information recorded by your care team.'],
  '/patient/appointments': ['My appointments', 'Review requests and appointment history.'],
  '/patient/book': ['Book an appointment', 'Choose a doctor and request a time.'],
  '/patient/history': ['Medical history', 'Clinical entries from your care team.'],
  '/patient/prescriptions': ['My prescriptions', 'Medication instructions recorded by your doctor.'],
  '/patient/labs': ['Lab results', 'Laboratory results shared with you.'],
  '/patient/notifications': ['Notifications', 'Updates recorded by the hospital system.'],
  '/access-denied': ['ممنوع الوصول', 'لم تسمح واجهة الـAPI لهذا الحساب بفتح الصفحة المطلوبة.'],
  '/admin/dashboard': ['Admin overview', 'Live operational metrics across MediCore.'],
  '/admin/doctors': ['Doctor management', 'Create and manage clinician accounts and profiles.'],
  '/admin/departments': ['Departments', 'Organize hospital departments and locations.'],
  '/admin/specialties': ['Specialties', 'Maintain the clinical specialty directory.'],
  '/admin/patients': ['Patient management', 'Review patient account and contact information.'],
  '/admin/appointments': ['Appointments', 'Review and manage appointment activity.'],
  '/admin/audit-logs': ['Audit logs', 'Review append-only administrative activity.'],
};

export default function AppShell() {
  const [mobileOpen, setMobileOpen] = useState(false);
  const { user, signOut } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [heading, subtitle] = titles[location.pathname] || ['Hospital workspace', 'Care operations at a glance.'];
  const initials = (user?.name || 'U').split(/\s+/).slice(0, 2).map((part) => part[0]).join('').toUpperCase();
  const isDoctor = user?.role?.toLowerCase() === 'doctor';
  const isPatient = user?.role?.toLowerCase() === 'patient';
  const isAdmin = user?.role?.toLowerCase() === 'admin';
  const navItems = isAdmin ? adminNavigation : isDoctor ? navigation : patientNavigation;

  function logout() {
    signOut();
    navigate('/login', { replace: true });
  }

  return <div className="app-shell">
    {mobileOpen && <button className="mobile-scrim" aria-label="Close navigation" onClick={() => setMobileOpen(false)} />}
    <aside className={`sidebar ${mobileOpen ? 'sidebar-open' : ''}`}>
      <div className="brand-lockup">
        <div className="brand-mark"><HeartPulse size={22} strokeWidth={2.3} /></div>
        <div><div className="brand-name">MediCore<span>.</span></div><div className="brand-caption">HOSPITAL & PATIENT CARE</div></div>
        <button className="icon-button sidebar-close" onClick={() => setMobileOpen(false)} aria-label="Close menu"><X size={18} /></button>
      </div>
      <div className="workspace-switcher">
        <div className="workspace-symbol"><Activity size={17} /></div>
        <div className="workspace-copy"><strong>Hospital workspace</strong><span>Clinical operations</span></div>
        <ArrowUpRight size={15} className="workspace-arrow" />
      </div>
      {(isDoctor || isPatient || isAdmin) && <><div className="nav-label">{isAdmin ? 'ADMINISTRATION' : isDoctor ? 'WORKSPACE' : 'PATIENT SERVICES'}</div>
      <nav className="primary-nav" aria-label="Primary navigation">
        {navItems.map(({ to, label, icon: Icon, end }) => <NavLink
          to={to} end={end} key={to} onClick={() => setMobileOpen(false)}
          className={({ isActive }) => `nav-link ${isActive ? 'nav-link-active' : ''}`}
        ><Icon size={18} strokeWidth={1.9} /><span>{label}</span>{label === 'Care relationships' && <span className="nav-new">LIVE</span>}</NavLink>)}
      </nav></>}
      {!isDoctor && !isPatient && !isAdmin && <div className="sidebar-access-note"><ShieldLockIcon /><span>حساب غير معروف الصلاحية.</span></div>}
      <div className="sidebar-foot">
        <div className="sidebar-status"><span className="status-dot" /> Role-protected session</div>
        <div className="sidebar-user">
          <div className="avatar avatar-sidebar">{initials}</div>
          <div className="sidebar-user-info"><strong>{user?.name || 'User account'}</strong><span>{user?.role || 'Unknown'} role</span></div>
          <button className="icon-button sidebar-logout" aria-label="Sign out" onClick={logout}><LogOut size={16} /></button>
        </div>
        <div className="sidebar-version">MEDICORE · 01.0</div>
      </div>
    </aside>

    <div className="main-column">
      <header className="topbar">
        <div className="topbar-left">
          <button className="icon-button mobile-menu" onClick={() => setMobileOpen(true)} aria-label="Open navigation"><Menu size={21} /></button>
          <div className="breadcrumbs"><span>Workspace</span><span className="crumb-divider">/</span><strong>{heading === 'Good morning' ? 'Overview' : heading}</strong></div>
        </div>
        <div className="topbar-right">
          <div className="secure-indicator"><span className="status-dot" /> Secure session</div>
          <div className="topbar-divider" />
          <button className="topbar-user" onClick={logout} title="Sign out">
            <div className="avatar">{initials}</div><span className="topbar-user-copy"><strong>{user?.name || 'User'}</strong><small>{user?.role || 'Unknown'}</small></span><LogOut size={15} className="topbar-logout" />
          </button>
        </div>
      </header>
      <main className="page-content">
        <div className="page-heading"><div><div className="eyebrow"><span className="eyebrow-line" /> HOSPITAL OPERATIONS</div><h1>{heading}</h1><p>{subtitle}</p></div>
          <div className="page-date">{new Intl.DateTimeFormat('en', { weekday: 'short', month: 'short', day: 'numeric', year: 'numeric' }).format(new Date())}</div>
        </div>
        <Outlet />
        <footer className="page-footer"><span>MediCore</span><span>Connected services use your hospital API permissions</span></footer>
      </main>
    </div>
  </div>;
}

function ShieldLockIcon() { return <span className="sidebar-lock">ROLE<span>•</span></span>; }
