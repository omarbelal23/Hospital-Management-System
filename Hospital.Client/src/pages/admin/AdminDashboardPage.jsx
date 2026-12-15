import { useEffect, useState } from 'react';
import { Activity, Building2, CalendarDays, CheckCircle2, Clock3, Stethoscope, Users, XCircle } from 'lucide-react';
import { Link } from 'react-router-dom';
import { useToast } from '../../context/ToastContext.jsx';
import { adminApi } from '../../services/adminApi.js';
import { getApiError } from '../../services/http.js';
import { formatClinicDate, formatClinicDateTime } from '../../utils/clinicTime.js';
import { EmptyState, ErrorState, LoadingState, StatCard } from '../../components/UI.jsx';

export default function AdminDashboardPage() {
  const [data, setData] = useState(null); const [loading, setLoading] = useState(true); const [error, setError] = useState(''); const [reload, setReload] = useState(0);
  useEffect(() => { const controller = new AbortController(); setLoading(true); setError('');
    adminApi.overview(controller.signal).then(setData).catch((e) => { if (!controller.signal.aborted) setError(getApiError(e)); }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [reload]);
  if (loading && !data) return <LoadingState label="Loading hospital operations from the database…" />;
  if (error && !data) return <ErrorState message={error} onRetry={() => setReload((x) => x + 1)} />;
  const maxMonthly = Math.max(1, ...(data.monthlyAppointments || []).map((item) => item.count));
  const maxStatus = Math.max(1, ...(data.appointmentStatuses || []).map((item) => item.count));
  const statuses = (data.appointmentStatuses || []).filter((x) => x.count > 0);
  return <div className="admin-dashboard">
    {error && <ErrorState title="Refresh failed" message={error} onRetry={() => setReload((x) => x + 1)} />}
    <div className="stats-grid admin-stats-grid">
      <StatCard label="Patients" value={data.totalPatients} note="Registered profiles" icon={Users} tone="blue" />
      <StatCard label="Active doctors" value={data.activeDoctors} note="Available clinician accounts" icon={Stethoscope} tone="teal" />
      <StatCard label="Appointments" value={data.totalAppointments} note="All recorded appointments" icon={CalendarDays} tone="violet" />
      <StatCard label="Today" value={data.todaysAppointments} note="Scheduled today" icon={Activity} tone="amber" />
      <StatCard label="Pending" value={data.pendingAppointments} note="Awaiting action" icon={Clock3} tone="amber" />
      <StatCard label="Completed" value={data.completedAppointments} note="Care delivered" icon={CheckCircle2} tone="teal" />
      <StatCard label="Cancelled" value={data.cancelledAppointments} note="Retained history" icon={XCircle} tone="blue" />
      <StatCard label="Departments" value={data.departments} note={`${data.specialties} specialties`} icon={Building2} tone="violet" />
    </div>
    <div className="dashboard-grid dashboard-grid-main admin-charts-grid">
      <section className="surface-card admin-chart-card"><div className="card-heading"><div><div className="section-eyebrow">APPOINTMENTS</div><h2>Monthly activity</h2><p>Database totals over the last 12 months.</p></div><CalendarDays size={19} /></div>
        {data.monthlyAppointments?.some((item) => item.count > 0) ? <div className="admin-month-chart">{data.monthlyAppointments.map((item) => <div className="admin-month-column" key={item.month} title={`${item.month}: ${item.count}`}><span>{item.count || ''}</span><div><i style={{ height: `${Math.max(item.count ? 8 : 2, item.count / maxMonthly * 100)}%` }} /></div><small>{item.month.slice(5)}</small></div>)}</div> : <EmptyState title="No appointments yet" message="Monthly totals will appear when appointments are recorded." icon={CalendarDays} />}
      </section>
      <section className="surface-card admin-chart-card"><div className="card-heading"><div><div className="section-eyebrow">STATUS MIX</div><h2>Appointment status</h2><p>Live counts grouped by recorded status.</p></div><Activity size={19} /></div>
        {statuses.length ? <div className="admin-status-chart">{statuses.map((item) => <div key={item.name}><div><span>{item.name}</span><strong>{item.count}</strong></div><i><b style={{ width: `${item.count / maxStatus * 100}%` }} /></i></div>)}</div> : <EmptyState title="No appointment activity" message="Status distribution will appear when appointments are created." icon={Activity} />}
      </section>
    </div>
    <div className="dashboard-grid dashboard-grid-bottom">
      <section className="surface-card admin-recent-card"><div className="card-heading card-heading-tight"><div><div className="section-eyebrow">PATIENT ACCOUNTS</div><h2>Recent registrations</h2><p>Newest accounts from the database.</p></div><Link className="button button-secondary button-small" to="/admin/patients">All patients</Link></div>
        {data.recentRegistrations?.length ? <div className="admin-recent-list">{data.recentRegistrations.map((row) => <div key={row.id}><span className="avatar avatar-patient">{row.name.slice(0, 1).toUpperCase()}</span><div><strong>{row.name}</strong><small>{row.email} · {formatClinicDate(row.registeredAtUtc)}</small></div><span className={`badge ${row.emailVerified && row.isActive ? 'badge-green' : 'badge-amber'}`}>{!row.isActive ? 'Inactive' : row.emailVerified ? 'Verified' : 'Unverified'}</span></div>)}</div> : <EmptyState title="No registrations yet" message="Recent patient accounts will appear here." icon={Users} />}
      </section>
      <section className="surface-card admin-recent-card"><div className="card-heading card-heading-tight"><div><div className="section-eyebrow">SCHEDULE</div><h2>Recent appointments</h2><p>Latest appointment requests and visits.</p></div><Link className="button button-secondary button-small" to="/admin/appointments">All appointments</Link></div>
        {data.recentAppointments?.length ? <div className="admin-recent-list">{data.recentAppointments.map((row) => <div key={row.id}><span className="admin-calendar-icon"><CalendarDays size={17} /></span><div><strong>{row.patientName} <span>with</span> {row.doctorName}</strong><small>{formatClinicDateTime(row.startsAt)}</small></div><span className="badge badge-blue">{row.status}</span></div>)}</div> : <EmptyState title="No appointments yet" message="New appointments will appear here." icon={CalendarDays} />}
      </section>
    </div>
    <div className="admin-dashboard-footnote">All statistics and charts are calculated by backend database queries. <button className="link-button" onClick={() => setReload((x) => x + 1)}>Refresh data</button></div>
  </div>;
}
