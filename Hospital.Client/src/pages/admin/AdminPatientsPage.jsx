import { useEffect, useState } from 'react';
import { Eye, UserRoundCheck, UserRoundX } from 'lucide-react';
import { Link } from 'react-router-dom';
import { Modal } from '../../components/UI.jsx';
import useDebouncedValue from '../../hooks/useDebouncedValue.js';
import { useToast } from '../../context/ToastContext.jsx';
import { formatClinicDate, formatClinicDateTime } from '../../utils/clinicTime.js';
import { adminApi } from '../../services/adminApi.js';
import { getApiError } from '../../services/http.js';
import { AdminBadge, AdminError, AdminLoading, AdminPager, AdminSearch, AdminTable } from './AdminShared.jsx';

export default function AdminPatientsPage() {
  const [page, setPage] = useState(1); const [search, setSearch] = useState(''); const debouncedSearch = useDebouncedValue(search, 250); const [active, setActive] = useState('');
  const [registeredFrom, setFrom] = useState(''); const [registeredTo, setTo] = useState(''); const [data, setData] = useState(null); const [error, setError] = useState('');
  const [loading, setLoading] = useState(true); const [refresh, setRefresh] = useState(0); const [selected, setSelected] = useState(null); const toast = useToast();
  useEffect(() => { const c = new AbortController(); setLoading(true); setError('');
    adminApi.patients({ search: debouncedSearch || undefined, active: active === '' ? undefined : active === 'true', registeredFrom: registeredFrom || undefined, registeredTo: registeredTo || undefined, page, size: 20 }, c.signal)
      .then(setData).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }).finally(() => { if (!c.signal.aborted) setLoading(false); }); return () => c.abort();
  }, [debouncedSearch, active, registeredFrom, registeredTo, page, refresh]);
  async function view(row) { try { setSelected(await adminApi.patient(row.id)); } catch (e) { toast(getApiError(e), 'error'); } }
  async function toggle(row) { try { await adminApi.setPatientActive(row.id, !row.isActive); toast(`Patient account ${row.isActive ? 'deactivated' : 'activated'}.`); setRefresh((x) => x + 1); } catch (e) { toast(getApiError(e), 'error'); } }
  const columns = [
    { key: 'patient', label: 'Patient', render: (r) => <div className="person-cell"><span className="avatar avatar-patient">{r.fullName.slice(0, 1).toUpperCase()}</span><div><strong>{r.fullName}</strong><small>Record #{r.id}</small></div></div> },
    { key: 'email', label: 'Email', render: (r) => <div>{r.email || '—'}<small className="admin-cell-sub">{r.phoneNumber || 'No phone number'}</small></div> },
    { key: 'registered', label: 'Registered', render: (r) => r.registeredAtUtc ? formatClinicDate(r.registeredAtUtc) : 'Legacy record' },
    { key: 'emailVerified', label: 'Verification', render: (r) => r.emailVerified === null ? <AdminBadge active label="Legacy account" /> : <AdminBadge active={r.emailVerified} label={r.emailVerified ? 'Verified' : 'Unverified'} /> },
    { key: 'active', label: 'Account', render: (r) => <AdminBadge active={r.isActive} /> },
    { key: 'actions', label: 'Actions', render: (r) => <div className="admin-row-actions"><button className="icon-button" title="View patient profile" aria-label={`View ${r.fullName}`} onClick={() => view(r)}><Eye size={16} /></button>{r.email && <button className="icon-button" title={r.isActive ? 'Deactivate account' : 'Activate account'} aria-label={`${r.isActive ? 'Deactivate' : 'Activate'} ${r.fullName}`} onClick={() => toggle(r)}>{r.isActive ? <UserRoundX size={16} /> : <UserRoundCheck size={16} />}</button>}</div> },
  ];
  return <div className="admin-page-stack"><div className="section-title-row"><div><div className="section-eyebrow">PATIENT SERVICES</div><h2>Patient accounts</h2><p>Search patient contact and account information. Clinical notes are not shown here.</p></div></div>
    <div className="surface-card admin-toolbar"><AdminSearch value={search} onChange={(v) => { setSearch(v); setPage(1); }} placeholder="Name, email, phone, record number" /><select aria-label="Filter account status" value={active} onChange={(e) => { setPage(1); setActive(e.target.value); }}><option value="">All account statuses</option><option value="true">Active</option><option value="false">Inactive</option></select><label className="admin-date-filter">Registered from<input type="date" value={registeredFrom} onChange={(e) => { setPage(1); setFrom(e.target.value); }} /></label><label className="admin-date-filter">Through<input type="date" value={registeredTo} onChange={(e) => { setPage(1); setTo(e.target.value); }} /></label></div>
    {loading && !data ? <AdminLoading /> : error && !data ? <AdminError message={error} retry={() => setRefresh((x) => x + 1)} /> : <><AdminTable columns={columns} rows={data?.items} empty="Try another filter. Patient clinical data remains protected." /><AdminPager page={page} pageSize={data?.pageSize || 20} total={data?.totalCount || 0} onChange={setPage} /></>}
    {selected && <Modal title="Patient profile" subtitle={`Patient record #${selected.id}`} onClose={() => setSelected(null)}><div className="admin-detail-grid">{[['Full name', selected.fullName], ['Email', selected.email], ['Phone', selected.phoneNumber], ['Date of birth', selected.dateOfBirth ? new Date(selected.dateOfBirth).toLocaleDateString() : '—'], ['Gender', selected.gender], ['Address', selected.address], ['Emergency contact', selected.emergencyContact], ['Assigned doctor', selected.doctorName], ['Registered', selected.registeredAtUtc ? formatClinicDateTime(selected.registeredAtUtc) : 'Legacy record'], ['Email verified', selected.emailVerified === null ? 'Legacy account' : selected.emailVerified ? 'Yes' : 'No'], ['Account status', selected.isActive ? 'Active' : 'Inactive']].map(([label, value]) => <div key={label}><span>{label}</span><strong>{value || '—'}</strong></div>)}</div><p className="form-info">Clinical history is available through authorized care workflows and is intentionally omitted from this account profile.</p><Link className="button button-secondary" to={`/admin/appointments?patientId=${selected.id}`} onClick={() => setSelected(null)}>View appointment history</Link></Modal>}
  </div>;
}
