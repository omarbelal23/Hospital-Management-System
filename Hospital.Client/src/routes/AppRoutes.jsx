import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { useAuth } from '../context/AuthContext.jsx';
import AppShell from '../layouts/AppShell.jsx';
import LoginPage from '../pages/LoginPage.jsx';
import RegisterPage from '../pages/RegisterPage.jsx';
import DoctorWorkspacePage from '../pages/DoctorWorkspacePage.jsx';
import AccessDeniedPage from '../pages/AccessDeniedPage.jsx';
import NotFoundPage from '../pages/NotFoundPage.jsx';
import PatientPortalPage from '../pages/PatientPortalPage.jsx';
import VerifyEmailPage from '../pages/VerifyEmailPage.jsx';
import ForgotPasswordPage from '../pages/ForgotPasswordPage.jsx';
import PrivacyPage from '../pages/PrivacyPage.jsx';
import ActivateDoctorPage from '../pages/ActivateDoctorPage.jsx';
import AdminDashboardPage from '../pages/admin/AdminDashboardPage.jsx';
import AdminDoctorsPage from '../pages/admin/AdminDoctorsPage.jsx';
import AdminDoctorDetailPage from '../pages/admin/AdminDoctorDetailPage.jsx';
import AdminCatalogPage from '../pages/admin/AdminCatalogPage.jsx';
import AdminPatientsPage from '../pages/admin/AdminPatientsPage.jsx';
import AdminAppointmentsPage from '../pages/admin/AdminAppointmentsPage.jsx';
import AdminAuditPage from '../pages/admin/AdminAuditPage.jsx';
import { doctorRouteRedirect, roleLandingPath } from '../utils/roleRouting.js';

function RequireAuth() {
  const { isAuthenticated } = useAuth();
  return isAuthenticated ? <Outlet /> : <Navigate to="/login" replace />;
}

function RequireDoctor() {
  const { user } = useAuth();
  const redirect = doctorRouteRedirect(user?.role);
  return redirect ? <Navigate to={redirect} replace /> : <Outlet />;
}

function RequirePatient() {
  const { isPatient, isDoctor } = useAuth();
  if (isPatient) return <Outlet />;
  return <Navigate to={isDoctor ? '/dashboard' : '/admin/dashboard'} replace />;
}

function RequireAdmin() {
  const { user } = useAuth();
  return String(user?.role || '').toLowerCase() === 'admin' ? <Outlet /> : <Navigate to={user?.role?.toLowerCase() === 'patient' ? '/patient' : '/dashboard'} replace />;
}

function RoleHomeRedirect() {
  const { user } = useAuth();
  return <Navigate to={roleLandingPath(user?.role)} replace />;
}

function PublicOnly({ children }) {
  const { isAuthenticated, user } = useAuth();
  if (!isAuthenticated) return children;
  return <Navigate to={roleLandingPath(user?.role)} replace />;
}

export default function AppRoutes() {
  return <Routes>
    <Route path="/login" element={<PublicOnly><LoginPage /></PublicOnly>} />
    <Route path="/register" element={<PublicOnly><RegisterPage /></PublicOnly>} />
    <Route path="/verify-email" element={<PublicOnly><VerifyEmailPage /></PublicOnly>} />
    <Route path="/forgot-password" element={<PublicOnly><ForgotPasswordPage /></PublicOnly>} />
    <Route path="/reset-password" element={<PublicOnly><ForgotPasswordPage /></PublicOnly>} />
    <Route path="/privacy" element={<PublicOnly><PrivacyPage /></PublicOnly>} />
    <Route path="/activate-doctor" element={<PublicOnly><ActivateDoctorPage /></PublicOnly>} />
    <Route element={<RequireAuth />}>
      <Route element={<AppShell />}>
        <Route path="access-denied" element={<AccessDeniedPage />} />
        <Route index element={<RoleHomeRedirect />} />
        <Route element={<RequireAdmin />}>
          <Route path="admin/dashboard" element={<AdminDashboardPage />} />
          <Route path="admin/doctors" element={<AdminDoctorsPage />} />
          <Route path="admin/doctors/:id" element={<AdminDoctorDetailPage />} />
          <Route path="admin/departments" element={<AdminCatalogPage kind="departments" />} />
          <Route path="admin/specialties" element={<AdminCatalogPage kind="specialties" />} />
          <Route path="admin/patients" element={<AdminPatientsPage />} />
          <Route path="admin/appointments" element={<AdminAppointmentsPage />} />
          <Route path="admin/audit-logs" element={<AdminAuditPage />} />
        </Route>
        <Route element={<RequireDoctor />}>
          <Route path="dashboard" element={<DoctorWorkspacePage />} />
        </Route>
        <Route element={<RequirePatient />}>
          <Route path="patient" element={<PatientPortalPage />} />
          <Route path="patient/profile" element={<PatientPortalPage section="profile" />} />
          <Route path="patient/clinical-profile" element={<PatientPortalPage section="clinical-profile" />} />
          <Route path="patient/appointments" element={<PatientPortalPage section="appointments" />} />
          <Route path="patient/book" element={<PatientPortalPage section="book" />} />
          <Route path="patient/history" element={<PatientPortalPage section="history" />} />
          <Route path="patient/prescriptions" element={<PatientPortalPage section="prescriptions" />} />
          <Route path="patient/labs" element={<PatientPortalPage section="labs" />} />
          <Route path="patient/notifications" element={<PatientPortalPage section="notifications" />} />
        </Route>
      </Route>
    </Route>
    <Route path="*" element={<NotFoundPage />} />
  </Routes>;
}
