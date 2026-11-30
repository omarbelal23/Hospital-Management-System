import { useEffect, useMemo, useState } from 'react';
import { Link } from 'react-router-dom';
import { Plus, Send, SquarePen, UserRoundCheck, UserRoundX } from 'lucide-react';
import { Modal } from '../../components/UI.jsx';
import useDebouncedValue from '../../hooks/useDebouncedValue.js';
import { useToast } from '../../context/ToastContext.jsx';
import { adminApi } from '../../services/adminApi.js';
import { getApiError } from '../../services/http.js';
import { AdminBadge, AdminError, AdminLoading, AdminPager, AdminSearch, AdminTable } from './AdminShared.jsx';

const blank = { fullName: '', email: '', phoneNumber: '', dateOfBirth: '', gender: '', address: '', medicalLicenseNumber: '', qualifications: '', yearsOfExperience: '0', consultationFee: '0', biography: '', departmentId: '', specialtyId: '', employmentStatus: 'Full-time', profileImagePath: '' };

export default function AdminDoctorsPage() {
  const [page, setPage] = useState(1); const [search, setSearch] = useState(''); const deferredSearch = useDebouncedValue(search, 250);
  const [active, setActive] = useState(''); const [departmentId, setDepartmentId] = useState(''); const [specialtyId, setSpecialtyId] = useState('');
  const [data, setData] = useState(null); const [departments, setDepartments] = useState([]); const [specialties, setSpecialties] = useState([]);
  const [error, setError] = useState(''); const [loading, setLoading] = useState(true); const [refresh, setRefresh] = useState(0);
  const [editing, setEditing] = useState(false); const [form, setForm] = useState(blank); const [busy, setBusy] = useState(false); const [formError, setFormError] = useState('');
  const toast = useToast();

  useEffect(() => { const c = new AbortController();
    Promise.all([adminApi.departments({ page: 1, size: 100, active: true }, c.signal), adminApi.specialties({ page: 1, size: 100, active: true }, c.signal)])
      .then(([d, s]) => { setDepartments(d.items); setSpecialties(s.items); }).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); });
    return () => c.abort();
  }, [refresh]);
  useEffect(() => { const c = new AbortController(); setLoading(true); setError('');
    adminApi.doctors({ search: deferredSearch || undefined, active: active === '' ? undefined : active === 'true', departmentId: departmentId || undefined, specialtyId: specialtyId || undefined, page, size: 20 }, c.signal)
      .then(setData).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }).finally(() => { if (!c.signal.aborted) setLoading(false); });
    return () => c.abort();
  }, [deferredSearch, active, departmentId, specialtyId, page, refresh]);

  const visibleSpecialties = useMemo(() => specialties.filter((s) => !form.departmentId || String(s.departmentId) === String(form.departmentId)), [specialties, form.departmentId]);
  function openCreate() { setEditing(null); setForm(blank); setFormError(''); }
  function openEdit(row) { setEditing(row); setForm({ ...blank, fullName: row.fullName, email: row.email, phoneNumber: row.phoneNumber || '', dateOfBirth: row.dateOfBirth?.slice(0, 10) || '', gender: row.gender || '', address: row.address || '', medicalLicenseNumber: row.licenseNumber, qualifications: row.qualifications, yearsOfExperience: String(row.yearsOfExperience), consultationFee: String(row.consultationFee), biography: row.biography || '', departmentId: String(row.departmentId || ''), specialtyId: String(row.specialtyId || ''), employmentStatus: row.employmentStatus || 'Full-time', profileImagePath: row.profileImagePath || '' }); setFormError(''); }
  async function submit(event) {
    event.preventDefault(); setFormError('');
    if (!form.departmentId || !form.specialtyId) { setFormError('Choose an active department and specialty.'); return; }
    const payload = { ...form, dateOfBirth: form.dateOfBirth || null, departmentId: Number(form.departmentId), specialtyId: Number(form.specialtyId), yearsOfExperience: Number(form.yearsOfExperience), consultationFee: Number(form.consultationFee) };
    setBusy(true);
    try {
      if (editing) { await adminApi.updateDoctor(editing.id, payload); toast('Doctor profile updated.'); }
      else { const created = await adminApi.createDoctor(payload); toast(created.invitationSent ? 'Doctor created and invitation sent.' : 'Doctor created. Invitation is pending email delivery.', created.invitationSent ? 'success' : 'info'); }
      setEditing(false); setRefresh((x) => x + 1);
    } catch (e) { setFormError(getApiError(e)); }
    finally { setBusy(false); }
  }
  async function toggle(row) {
    try { await adminApi.setDoctorActive(row.id, !row.isActive); toast(`Doctor account ${row.isActive ? 'deactivated' : 'activated'}.`); setRefresh((x) => x + 1); }
    catch (e) { toast(getApiError(e), 'error'); }
  }
  async function resend(row) {
    try { await adminApi.resendDoctorInvitation(row.id); toast('Doctor invitation sent.'); setRefresh((x) => x + 1); }
    catch (e) { toast(getApiError(e), 'error'); }
  }
  const columns = [
    { key: 'doctor', label: 'Doctor', render: (r) => <div className="person-cell"><span className="avatar avatar-patient">{r.fullName.slice(0, 1).toUpperCase()}</span><div><Link to={`/admin/doctors/${r.id}`}><strong>{r.fullName}</strong></Link><small>{r.email}</small></div></div> },
    { key: 'specialty', label: 'Department / specialty', render: (r) => <><strong>{r.specialtyName || '—'}</strong><small className="admin-cell-sub">{r.departmentName || 'Unassigned'}</small></> },
    { key: 'licenseNumber', label: 'License' },
    { key: 'experience', label: 'Experience', render: (r) => `${r.yearsOfExperience} years` },
    { key: 'status', label: 'Status', render: (r) => <div className="admin-badge-stack"><AdminBadge active={r.isActive} /><AdminBadge active={r.emailVerified} label={r.emailVerified ? 'Activated' : 'Invite pending'} /></div> },
    { key: 'actions', label: 'Actions', render: (r) => <div className="admin-row-actions"><button className="icon-button" title="Edit doctor" aria-label={`Edit ${r.fullName}`} onClick={() => openEdit(r)}><SquarePen size={16} /></button>{!r.emailVerified && <button className="icon-button" title="Resend invitation" aria-label={`Resend invitation to ${r.fullName}`} onClick={() => resend(r)}><Send size={16} /></button>}<button className="icon-button" title={r.isActive ? 'Deactivate doctor' : 'Activate doctor'} aria-label={`${r.isActive ? 'Deactivate' : 'Activate'} ${r.fullName}`} onClick={() => toggle(r)}>{r.isActive ? <UserRoundX size={16} /> : <UserRoundCheck size={16} />}</button></div> },
  ];

  return <div className="admin-page-stack">
    <div className="section-title-row"><div><div className="section-eyebrow">CLINICAL TEAM</div><h2>Doctors</h2><p>Manage clinician profiles and send secure account invitations.</p></div><button className="button button-primary" onClick={openCreate}><Plus size={16} /> Add doctor</button></div>
    <div className="surface-card admin-toolbar"><AdminSearch value={search} onChange={(v) => { setPage(1); setSearch(v); }} placeholder="Search name, email, license" /><select aria-label="Filter by department" value={departmentId} onChange={(e) => { setPage(1); setDepartmentId(e.target.value); setSpecialtyId(''); }}><option value="">All departments</option>{departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select><select aria-label="Filter by specialty" value={specialtyId} onChange={(e) => { setPage(1); setSpecialtyId(e.target.value); }}><option value="">All specialties</option>{specialties.filter((s) => !departmentId || String(s.departmentId) === departmentId).map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select><select aria-label="Filter by status" value={active} onChange={(e) => { setPage(1); setActive(e.target.value); }}><option value="">All statuses</option><option value="true">Active</option><option value="false">Inactive</option></select></div>
    {loading && !data ? <AdminLoading /> : error && !data ? <AdminError message={error} retry={() => setRefresh((x) => x + 1)} /> : <><AdminTable columns={columns} rows={data?.items} empty="Try a different search or add a doctor." /><AdminPager page={page} pageSize={data?.pageSize || 20} total={data?.totalCount || 0} onChange={setPage} /></>}
    {editing !== false && <Modal title={editing ? 'Edit doctor profile' : 'Create doctor account'} subtitle={editing ? 'Update professional details. Sign-in email changes require a separate verification flow.' : 'A secure, one-time invitation will be emailed when delivery is configured.'} onClose={() => setEditing(false)} width="large">
      <form className="auth-form admin-doctor-form" onSubmit={submit}>
        <label className="field"><span>Full name</span><input required minLength="2" maxLength="100" value={form.fullName} onChange={(e) => setForm({ ...form, fullName: e.target.value })} /></label>
        <label className="field"><span>Email</span><input type="email" required maxLength="254" disabled={Boolean(editing)} value={form.email} onChange={(e) => setForm({ ...form, email: e.target.value })} /></label>
        <label className="field"><span>Phone</span><input type="tel" required minLength="7" maxLength="30" value={form.phoneNumber} onChange={(e) => setForm({ ...form, phoneNumber: e.target.value })} /></label>
        <label className="field"><span>Date of birth</span><input type="date" value={form.dateOfBirth} onChange={(e) => setForm({ ...form, dateOfBirth: e.target.value })} /></label>
        <label className="field"><span>Gender</span><input maxLength="30" value={form.gender} onChange={(e) => setForm({ ...form, gender: e.target.value })} /></label>
        <label className="field"><span>Medical license number</span><input required minLength="4" maxLength="80" value={form.medicalLicenseNumber} onChange={(e) => setForm({ ...form, medicalLicenseNumber: e.target.value })} /></label>
        <label className="field"><span>Department</span><select required value={form.departmentId} onChange={(e) => setForm({ ...form, departmentId: e.target.value, specialtyId: '' })}><option value="">Select department</option>{departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select></label>
        <label className="field"><span>Specialty</span><select required value={form.specialtyId} onChange={(e) => setForm({ ...form, specialtyId: e.target.value })}><option value="">Select specialty</option>{visibleSpecialties.map((s) => <option key={s.id} value={s.id}>{s.name}</option>)}</select></label>
        <label className="field"><span>Qualifications</span><input required minLength="2" maxLength="500" value={form.qualifications} onChange={(e) => setForm({ ...form, qualifications: e.target.value })} /></label>
        <label className="field"><span>Employment status</span><select required value={form.employmentStatus} onChange={(e) => setForm({ ...form, employmentStatus: e.target.value })}><option>Full-time</option><option>Part-time</option><option>Contract</option></select></label>
        <label className="field"><span>Years of experience</span><input type="number" min="0" max="70" value={form.yearsOfExperience} onChange={(e) => setForm({ ...form, yearsOfExperience: e.target.value })} /></label>
        <label className="field"><span>Consultation fee</span><input type="number" min="0" max="1000000" step="0.01" value={form.consultationFee} onChange={(e) => setForm({ ...form, consultationFee: e.target.value })} /></label>
        <label className="field"><span>Address</span><input maxLength="300" value={form.address} onChange={(e) => setForm({ ...form, address: e.target.value })} /></label>
        <label className="field field-full"><span>Biography</span><textarea rows="3" maxLength="3000" value={form.biography} onChange={(e) => setForm({ ...form, biography: e.target.value })} /></label>
        <label className="field field-full"><span>Profile image URL (optional)</span><input type="url" maxLength="500" value={form.profileImagePath} onChange={(e) => setForm({ ...form, profileImagePath: e.target.value })} /></label>
        {formError && <div className="inline-error field-full" role="alert">{formError}</div>}
        <div className="form-actions field-full"><button type="button" className="button button-secondary" onClick={() => setEditing(false)}>Cancel</button><button className="button button-primary" disabled={busy}>{busy ? 'Saving…' : editing ? 'Save changes' : 'Create and invite doctor'}</button></div>
      </form>
    </Modal>}
  </div>;
}
