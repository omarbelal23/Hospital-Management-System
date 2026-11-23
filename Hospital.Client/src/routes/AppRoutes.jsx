import { Navigate, Outlet, Route, Routes } from 'react-router-dom';
import { useAuth } from '../context/AuthContext.jsx';
import AppShell from '../layouts/AppShell.jsx';
import LoginPage from '../pages/LoginPage.jsx';
import RegisterPage from '../pages/RegisterPage.jsx';
import DashboardPage from '../pages/DashboardPage.jsx';
import PatientsPage from '../pages/PatientsPage.jsx';
import DoctorsPage from '../pages/DoctorsPage.jsx';
import RelationshipsPage from '../pages/RelationshipsPage.jsx';
import AccessDeniedPage from '../pages/AccessDeniedPage.jsx';
import NotFoundPage from '../pages/NotFoundPage.jsx';
import PatientPortalPage from '../pages/PatientPortalPage.jsx';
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
  return <Navigate to={isDoctor ? '/dashboard' : '/access-denied'} replace />;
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
    <Route element={<RequireAuth />}>
      <Route element={<AppShell />}>
        <Route path="access-denied" element={<AccessDeniedPage />} />
        <Route index element={<RoleHomeRedirect />} />
        <Route element={<RequireDoctor />}>
          <Route path="dashboard" element={<DashboardPage />} />
          <Route path="patients" element={<PatientsPage />} />
          <Route path="doctors" element={<DoctorsPage />} />
          <Route path="relationships" element={<RelationshipsPage />} />
        </Route>
        <Route element={<RequirePatient />}>
          <Route path="patient" element={<PatientPortalPage />} />
          <Route path="patient/profile" element={<PatientPortalPage section="profile" />} />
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
