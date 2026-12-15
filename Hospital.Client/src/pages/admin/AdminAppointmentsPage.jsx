import { useEffect, useState } from 'react';
import { Ban, CalendarClock } from 'lucide-react';
import { useSearchParams } from 'react-router-dom';
import { Modal } from '../../components/UI.jsx';
import useDebouncedValue from '../../hooks/useDebouncedValue.js';
import { useToast } from '../../context/ToastContext.jsx';
import { formatClinicDateTime } from '../../utils/clinicTime.js';
import { adminApi } from '../../services/adminApi.js';
import { getApiError } from '../../services/http.js';
import { AdminBadge, AdminError, AdminLoading, AdminPager, AdminSearch, AdminTable } from './AdminShared.jsx';

export default function AdminAppointmentsPage() {
  const [params] = useSearchParams(); const [page, setPage] = useState(1); const [search, setSearch] = useState(''); const debouncedSearch = useDebouncedValue(search, 250);
  const [from, setFrom] = useState(''); const [to, setTo] = useState(''); const [status, setStatus] = useState(''); const [doctorId, setDoctorId] = useState(params.get('doctorId') || ''); const [patientId, setPatientId] = useState(params.get('patientId') || ''); const [departmentId, setDepartmentId] = useState('');
  const [doctors, setDoctors] = useState([]); const [departments, setDepartments] = useState([]); const [data, setData] = useState(null); const [loading, setLoading] = useState(true); const [error, setError] = useState(''); const [refresh, setRefresh] = useState(0);
  const [cancelling, setCancelling] = useState(null); const [reason, setReason] = useState(''); const [busy, setBusy] = useState(false); const [formError, setFormError] = useState(''); const toast = useToast();
  useEffect(() => { const c = new AbortController(); Promise.all([adminApi.doctors({ page: 1, size: 100 }, c.signal), adminApi.departments({ page: 1, size: 100 }, c.signal)])
    .then(([d, dep]) => { setDoctors(d.items); setDepartments(dep.items); }).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }); return () => c.abort(); }, [refresh]);
  useEffect(() => { const c = new AbortController(); setLoading(true); setError('');
    adminApi.appointments({ search: debouncedSearch || undefined, from: from || undefined, to: to || undefined, status: status || undefined, doctorId: doctorId || undefined, patientId: patientId || undefined, departmentId: departmentId || undefined, page, size: 20 }, c.signal)
      .then(setData).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }).finally(() => { if (!c.signal.aborted) setLoading(false); }); return () => c.abort();
  }, [debouncedSearch, from, to, status, doctorId, patientId, departmentId, page, refresh]);
  async function cancel(event) { event.preventDefault(); if (reason.trim().length < 3) { setFormError('Enter a cancellation reason of at least 3 characters.'); return; } setBusy(true); setFormError('');
    try { await adminApi.cancelAppointment(cancelling.id, reason.trim()); toast('Appointment cancelled and audit event recorded.'); setCancelling(null); setReason(''); setRefresh((x) => x + 1); }
    catch (e) { setFormError(getApiError(e)); } finally { setBusy(false); }
  }
  const columns = [
    { key: 'id', label: 'Appointment', render: (r) => <div><strong>#{r.id}</strong><small className="admin-cell-sub">{formatClinicDateTime(r.startsAt)}</small></div> },
    { key: 'patient', label: 'Patient', render: (r) => <div><strong>{r.patientName}</strong><small className="admin-cell-sub">{r.patientEmail || `Record #${r.patientId}`}</small></div> },
    { key: 'doctor', label: 'Doctor', render: (r) => <div><strong>{r.doctorName}</strong><small className="admin-cell-sub">{r.specialty || 'No specialty'} · {r.departmentName || 'No department'}</small></div> },
    { key: 'status', label: 'Status', render: (r) => <AdminBadge active={r.status === 'Confirmed' || r.status === 'Completed'} label={r.status} /> },
    { key: 'reason', label: 'Visit reason', render: (r) => r.reason || '—' },
    { key: 'action', label: 'Action', render: (r) => ['Pending', 'Confirmed'].includes(r.status) ? <button className="button button-danger button-small" onClick={() => { setCancelling(r); setFormError(''); }}><Ban size={14} /> Cancel</button> : r.cancellationReason ? <span className="muted-cell">{r.cancellationReason}</span> : '—' },
  ];
  return <div className="admin-page-stack"><div className="section-title-row"><div><div className="section-eyebrow">SCHEDULING</div><h2>Appointments</h2><p>Filter live appointment records and retain a reason for administrative cancellations.</p></div></div>
    <div className="surface-card admin-toolbar admin-toolbar-wrap"><AdminSearch value={search} onChange={(v) => { setSearch(v); setPage(1); }} placeholder="Search patient or doctor" /><select aria-label="Filter by status" value={status} onChange={(e) => { setStatus(e.target.value); setPage(1); }}><option value="">All statuses</option>{['Pending', 'Confirmed', 'Rejected', 'Completed', 'Cancelled'].map((x) => <option key={x}>{x}</option>)}</select><select aria-label="Filter by doctor" value={doctorId} onChange={(e) => { setDoctorId(e.target.value); setPage(1); }}><option value="">All doctors</option>{doctors.map((d) => <option key={d.id} value={d.id}>{d.fullName}</option>)}</select><select aria-label="Filter by department" value={departmentId} onChange={(e) => { setDepartmentId(e.target.value); setPage(1); }}><option value="">All departments</option>{departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select><label className="admin-date-filter">From<input type="date" value={from} onChange={(e) => { setFrom(e.target.value); setPage(1); }} /></label><label className="admin-date-filter">To<input type="date" value={to} onChange={(e) => { setTo(e.target.value); setPage(1); }} /></label><label className="admin-inline-filter">Patient record #<input type="number" min="1" value={patientId} onChange={(e) => { setPatientId(e.target.value); setPage(1); }} /></label></div>
    {loading && !data ? <AdminLoading /> : error && !data ? <AdminError message={error} retry={() => setRefresh((x) => x + 1)} /> : <><AdminTable columns={columns} rows={data?.items} empty="No appointments match the selected filters." /><AdminPager page={page} pageSize={data?.pageSize || 20} total={data?.totalCount || 0} onChange={setPage} /></>}
    {cancelling && <Modal title={`Cancel appointment #${cancelling.id}`} subtitle={`${cancelling.patientName} · ${formatClinicDateTime(cancelling.startsAt)}`} onClose={() => setCancelling(null)}><form className="auth-form" onSubmit={cancel}><label className="field"><span>Reason for cancellation</span><textarea required minLength="3" maxLength="500" rows="4" value={reason} onChange={(e) => setReason(e.target.value)} /></label>{formError && <div className="inline-error" role="alert">{formError}</div>}<p className="form-info"><CalendarClock size={15} /> The appointment history is retained and the cancellation is added to the admin audit log.</p><div className="form-actions"><button type="button" className="button button-secondary" onClick={() => setCancelling(null)}>Keep appointment</button><button className="button button-danger" disabled={busy}>{busy ? 'Cancelling…' : 'Cancel appointment'}</button></div></form></Modal>}
  </div>;
}
