import { useEffect, useState } from 'react';
import { Plus, SquarePen, ToggleLeft, ToggleRight } from 'lucide-react';
import { Modal } from '../../components/UI.jsx';
import useDebouncedValue from '../../hooks/useDebouncedValue.js';
import { useToast } from '../../context/ToastContext.jsx';
import { adminApi } from '../../services/adminApi.js';
import { getApiError } from '../../services/http.js';
import { AdminBadge, AdminError, AdminLoading, AdminPager, AdminSearch, AdminTable } from './AdminShared.jsx';

const emptyDepartment = { name: '', description: '', location: '', contactNumber: '' };
const emptySpecialty = { name: '', description: '', departmentId: '' };

export default function AdminCatalogPage({ kind }) {
  const specialty = kind === 'specialties'; const [page, setPage] = useState(1); const [search, setSearch] = useState(''); const debouncedSearch = useDebouncedValue(search, 250);
  const [departmentFilter, setDepartmentFilter] = useState(''); const [departments, setDepartments] = useState([]); const [data, setData] = useState(null);
  const [active, setActive] = useState(''); const [error, setError] = useState(''); const [loading, setLoading] = useState(true); const [refresh, setRefresh] = useState(0);
  const [editing, setEditing] = useState(false); const [form, setForm] = useState(emptyDepartment); const [formError, setFormError] = useState(''); const [busy, setBusy] = useState(false); const toast = useToast();
  useEffect(() => { const c = new AbortController(); adminApi.departments({ page: 1, size: 100, active: true }, c.signal).then((x) => setDepartments(x.items)).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }); return () => c.abort(); }, [refresh]);
  useEffect(() => { const c = new AbortController(); setLoading(true); setError('');
    const params = { search: debouncedSearch || undefined, active: active === '' ? undefined : active === 'true', page, size: 20 };
    const request = specialty ? adminApi.specialties({ ...params, departmentId: departmentFilter || undefined }, c.signal) : adminApi.departments(params, c.signal);
    request.then(setData).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }).finally(() => { if (!c.signal.aborted) setLoading(false); }); return () => c.abort();
  }, [specialty, debouncedSearch, active, page, departmentFilter, refresh]);
  function beginCreate() { setForm(specialty ? emptySpecialty : emptyDepartment); setFormError(''); setEditing(null); }
  function beginEdit(row) { setForm(specialty ? { name: row.name, description: row.description || '', departmentId: String(row.departmentId) } : { name: row.name, description: row.description || '', location: row.location || '', contactNumber: row.contactNumber || '' }); setEditing(row); setFormError(''); }
  async function save(event) { event.preventDefault(); setBusy(true); setFormError(''); const payload = specialty ? { ...form, departmentId: Number(form.departmentId) } : form;
    try { if (editing) await (specialty ? adminApi.updateSpecialty(editing.id, payload) : adminApi.updateDepartment(editing.id, payload)); else await (specialty ? adminApi.createSpecialty(payload) : adminApi.createDepartment(payload)); toast(`${specialty ? 'Specialty' : 'Department'} ${editing ? 'updated' : 'created'}.`); setEditing(false); setRefresh((x) => x + 1); }
    catch (e) { setFormError(getApiError(e)); } finally { setBusy(false); }
  }
  async function toggle(row) { try { await (specialty ? adminApi.setSpecialtyActive(row.id, !row.isActive) : adminApi.setDepartmentActive(row.id, !row.isActive)); toast(`${specialty ? 'Specialty' : 'Department'} ${row.isActive ? 'deactivated' : 'activated'}.`); setRefresh((x) => x + 1); } catch (e) { toast(getApiError(e), 'error'); } }
  const columns = specialty ? [
    { key: 'name', label: 'Specialty', render: (r) => <div><strong>{r.name}</strong><small className="admin-cell-sub">{r.description || 'No description'}</small></div> },
    { key: 'departmentName', label: 'Department' }, { key: 'doctorCount', label: 'Doctors' },
    { key: 'status', label: 'Status', render: (r) => <AdminBadge active={r.isActive} /> },
    { key: 'actions', label: 'Actions', render: (r) => <div className="admin-row-actions"><button className="icon-button" title="Edit" onClick={() => beginEdit(r)}><SquarePen size={16} /></button><button className="icon-button" title={r.isActive ? 'Deactivate' : 'Activate'} onClick={() => toggle(r)}>{r.isActive ? <ToggleRight size={17} /> : <ToggleLeft size={17} />}</button></div> },
  ] : [
    { key: 'name', label: 'Department', render: (r) => <div><strong>{r.name}</strong><small className="admin-cell-sub">{r.description || 'No description'}</small></div> },
    { key: 'location', label: 'Location / floor' }, { key: 'contactNumber', label: 'Contact' }, { key: 'doctorCount', label: 'Doctors' },
    { key: 'status', label: 'Status', render: (r) => <AdminBadge active={r.isActive} /> },
    { key: 'actions', label: 'Actions', render: (r) => <div className="admin-row-actions"><button className="icon-button" title="Edit" onClick={() => beginEdit(r)}><SquarePen size={16} /></button><button className="icon-button" title={r.isActive ? 'Deactivate' : 'Activate'} onClick={() => toggle(r)}>{r.isActive ? <ToggleRight size={17} /> : <ToggleLeft size={17} />}</button></div> },
  ];
  return <div className="admin-page-stack">
    <div className="section-title-row"><div><div className="section-eyebrow">ORGANIZATION</div><h2>{specialty ? 'Medical specialties' : 'Departments'}</h2><p>{specialty ? 'Connect clinical specialties to active departments.' : 'Maintain hospital units and their directory details.'}</p></div><button className="button button-primary" onClick={beginCreate}><Plus size={16} /> Add {specialty ? 'specialty' : 'department'}</button></div>
    <div className="surface-card admin-toolbar"><AdminSearch value={search} onChange={(x) => { setSearch(x); setPage(1); }} placeholder={`Search ${specialty ? 'specialties' : 'departments'}`} />{specialty && <select aria-label="Filter by department" value={departmentFilter} onChange={(e) => { setDepartmentFilter(e.target.value); setPage(1); }}><option value="">All departments</option>{departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select>}<select aria-label="Filter by status" value={active} onChange={(e) => { setActive(e.target.value); setPage(1); }}><option value="">All statuses</option><option value="true">Active</option><option value="false">Inactive</option></select></div>
    {loading && !data ? <AdminLoading /> : error && !data ? <AdminError message={error} retry={() => setRefresh((x) => x + 1)} /> : <><AdminTable columns={columns} rows={data?.items} empty={`No ${specialty ? 'specialties' : 'departments'} found.`} /><AdminPager page={page} pageSize={data?.pageSize || 20} total={data?.totalCount || 0} onChange={setPage} /></>}
    {editing !== false && <Modal title={`${editing ? 'Edit' : 'Add'} ${specialty ? 'specialty' : 'department'}`} onClose={() => setEditing(false)}>
      <form className="auth-form" onSubmit={save}><label className="field"><span>Name</span><input required minLength="2" maxLength="120" value={form.name} onChange={(e) => setForm({ ...form, name: e.target.value })} /></label>
        {specialty ? <label className="field"><span>Department</span><select required value={form.departmentId} onChange={(e) => setForm({ ...form, departmentId: e.target.value })}><option value="">Select active department</option>{departments.map((d) => <option key={d.id} value={d.id}>{d.name}</option>)}</select></label> : <><label className="field"><span>Location / floor</span><input maxLength="150" value={form.location} onChange={(e) => setForm({ ...form, location: e.target.value })} /></label><label className="field"><span>Contact number</span><input type="tel" maxLength="30" value={form.contactNumber} onChange={(e) => setForm({ ...form, contactNumber: e.target.value })} /></label></>}
        <label className="field"><span>Description</span><textarea rows="3" maxLength="1000" value={form.description} onChange={(e) => setForm({ ...form, description: e.target.value })} /></label>
        {formError && <div className="inline-error" role="alert">{formError}</div>}<div className="form-actions"><button className="button button-secondary" type="button" onClick={() => setEditing(false)}>Cancel</button><button className="button button-primary" disabled={busy}>{busy ? 'Saving…' : 'Save'}</button></div>
      </form>
    </Modal>}
  </div>;
}
