import { useEffect, useState } from 'react';
import { ArrowDownAZ, HeartPulse, Eye, Pencil, Plus, RefreshCw, Search, Stethoscope, Trash2, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { doctorsApi } from '../services/doctorsApi.js';
import { getApiError } from '../services/http.js';
import { useToast } from '../context/ToastContext.jsx';
import useDebouncedValue from '../hooks/useDebouncedValue.js';
import { Badge, EmptyState, ErrorState, LoadingState, Modal, PageTitle, Pagination, SearchBox } from '../components/UI.jsx';
import { ConfirmDelete, DoctorForm } from '../components/Forms.jsx';

function initials(name = '') { return name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]).join('').toUpperCase() || '—'; }

export default function DoctorsPage() {
  const [mode, setMode] = useState('all');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [records, setRecords] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [refreshKey, setRefreshKey] = useState(0);
  const [formDoctor, setFormDoctor] = useState(undefined);
  const [detail, setDetail] = useState(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailError, setDetailError] = useState('');
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [busy, setBusy] = useState(false);
  const notify = useToast();
  const debouncedSearch = useDebouncedValue(search);
  const pageSize = 10;

  useEffect(() => {
    const controller = new AbortController();
    const load = async () => {
      setLoading(true); setError('');
      try {
        let result;
        if (mode === 'adult') result = await doctorsApi.adultDoctors(controller.signal);
        else if (mode === 'linked') result = await doctorsApi.withPatients(controller.signal);
        else if (mode === 'sorted') result = await doctorsApi.sorted(controller.signal);
        else if (mode === 'search') result = await doctorsApi.search(debouncedSearch.trim(), controller.signal);
        else result = await doctorsApi.page(page, pageSize, controller.signal);
        if (!controller.signal.aborted) setRecords(Array.isArray(result) ? result : []);
      } catch (requestError) { if (!controller.signal.aborted) setError(getApiError(requestError)); }
      finally { if (!controller.signal.aborted) setLoading(false); }
    };
    if (mode === 'search' && !debouncedSearch.trim()) { setRecords([]); setLoading(false); return () => controller.abort(); }
    load();
    return () => controller.abort();
  }, [mode, debouncedSearch, page, refreshKey]);

  function refresh() { setRefreshKey((value) => value + 1); }
  function chooseMode(value) { setMode(value); setPage(1); setSearch(''); }
  function updateSearch(value) { setSearch(value); setPage(1); setMode(value.trim() ? 'search' : 'all'); }
  async function openDetail(id) {
    setDetail(null); setDetailError(''); setDetailLoading(true);
    try { setDetail(await doctorsApi.get(id)); }
    catch (requestError) { setDetailError(getApiError(requestError)); }
    finally { setDetailLoading(false); }
  }
  async function saveDoctor(payload) {
    setBusy(true);
    try {
      if (formDoctor?.id) { await doctorsApi.update(formDoctor.id, payload); notify('Doctor record updated.'); }
      else { await doctorsApi.create(payload); notify('Doctor record created.'); setPage(1); }
      setFormDoctor(undefined); refresh();
    } catch (requestError) { notify(getApiError(requestError), 'error'); }
    finally { setBusy(false); }
  }
  async function deleteDoctor() {
    setBusy(true);
    try { await doctorsApi.remove(deleteTarget.id); notify('Doctor record deleted.'); setDeleteTarget(null); refresh(); }
    catch (requestError) { notify(getApiError(requestError), 'error'); }
    finally { setBusy(false); }
  }

  const modeCaption = { all: 'Page of doctor records', adult: 'Doctors linked to at least one adult patient', linked: 'Doctors with one or more patient links', sorted: 'Name ascending', search: `Search results for “${search.trim()}”` }[mode];
  return <div className="records-page">
    <PageTitle eyebrow="CLINICAL TEAM" title="Doctor directory" description="Provider profiles, specialties, and patient-care links." action={<button className="button button-primary" onClick={() => setFormDoctor(null)}><Plus size={17} /> Add doctor</button>} />
    <section className="surface-card records-card">
      <div className="records-toolbar records-toolbar-wrap">
        <div className="filter-tabs doctor-filter-tabs" role="tablist" aria-label="Doctor views">
          <button role="tab" aria-selected={mode === 'all' || mode === 'search'} className={mode === 'all' || mode === 'search' ? 'filter-tab tab-active' : 'filter-tab'} onClick={() => chooseMode('all')}><Stethoscope size={15} /> All doctors</button>
          <button role="tab" aria-selected={mode === 'adult'} className={mode === 'adult' ? 'filter-tab tab-active' : 'filter-tab'} onClick={() => chooseMode('adult')}><HeartPulse size={15} /> Treat adults</button>
          <button role="tab" aria-selected={mode === 'linked'} className={mode === 'linked' ? 'filter-tab tab-active' : 'filter-tab'} onClick={() => chooseMode('linked')}><Users size={15} /> With patients</button>
          <button role="tab" aria-selected={mode === 'sorted'} className={mode === 'sorted' ? 'filter-tab tab-active' : 'filter-tab'} onClick={() => chooseMode('sorted')}><ArrowDownAZ size={15} /> Name order</button>
        </div>
        <div className="toolbar-actions"><SearchBox value={search} onChange={updateSearch} placeholder="Search doctors by name…" /><button className="icon-button refresh-button" onClick={refresh} title="Refresh records" aria-label="Refresh records"><RefreshCw size={16} /></button></div>
      </div>
      <div className="records-caption"><span>{modeCaption}</span><span className="live-caption"><i /> Live API</span></div>
      {error ? <div className="records-error"><ErrorState message={error} onRetry={refresh} /></div> : loading ? <LoadingState label="Loading doctor records…" /> : records.length === 0 ? <EmptyState title={mode === 'search' ? 'No matching doctors' : page > 1 && mode === 'all' ? 'No more records on this page' : 'No doctor records found'} message={mode === 'search' ? 'Try another name or clear the search.' : 'The API returned no records for this view.'} icon={Stethoscope} action={mode !== 'all' ? <button className="button button-secondary button-small" onClick={() => chooseMode('all')}>Show all doctors</button> : page > 1 ? <button className="button button-secondary button-small" onClick={() => setPage((value) => value - 1)}>Previous page</button> : null} /> : <>
        <div className="table-scroll"><table className="data-table doctor-table"><thead><tr><th>Doctor</th><th>Specialty</th><th>Patient links</th><th className="actions-heading">Actions</th></tr></thead><tbody>{records.map((doctor) => <tr key={doctor.id}><td><div className="person-cell"><div className="avatar avatar-doctor">{initials(doctor.name)}</div><div><strong>{doctor.name || 'Unnamed doctor'}</strong><small>Provider #{doctor.id}</small></div></div></td><td><Badge tone="violet">{doctor.specialty || 'Unspecified'}</Badge></td><td>{Array.isArray(doctor.patients) ? <span className="link-count"><Users size={15} /> {doctor.patients.length} linked</span> : <span className="muted-cell">View relationships</span>}</td><td><div className="row-actions"><button className="icon-button" title="View doctor" aria-label={`View ${doctor.name}`} onClick={() => openDetail(doctor.id)}><Eye size={16} /></button><button className="icon-button" title="Edit doctor" aria-label={`Edit ${doctor.name}`} onClick={() => setFormDoctor(doctor)}><Pencil size={15} /></button><button className="icon-button icon-danger" title="Delete doctor" aria-label={`Delete ${doctor.name}`} onClick={() => setDeleteTarget(doctor)}><Trash2 size={15} /></button></div></td></tr>)}</tbody></table></div>
        {mode === 'all' && <Pagination page={page} pageSize={pageSize} rowCount={records.length} onChange={setPage} />}
        {mode === 'search' && <div className="pagination-bar"><span>{records.length} result{records.length === 1 ? '' : 's'} · returned by name search</span><span className="pagination-hint">Search is provided by the API</span></div>}
        {mode === 'adult' && <div className="pagination-bar"><span>{records.length} doctor{records.length === 1 ? '' : 's'}</span><span className="pagination-hint">At least one linked patient aged 18+ · API filter</span></div>}
        {mode === 'linked' && <div className="pagination-bar"><span>{records.length} doctor{records.length === 1 ? '' : 's'}</span><span className="pagination-hint">Doctors without patients are omitted by the API</span></div>}
        {mode === 'sorted' && <div className="pagination-bar"><span>{records.length} doctor{records.length === 1 ? '' : 's'}</span><span className="pagination-hint">Name ascending · API sort</span></div>}
      </>}
    </section>
    <div className="data-note"><Stethoscope size={15} /><span>The adult-care filter uses patient ages; it does not represent the age of the doctor.</span></div>
    {formDoctor !== undefined && <DoctorForm doctor={formDoctor} busy={busy} onClose={() => setFormDoctor(undefined)} onSubmit={saveDoctor} />}
    {deleteTarget && <ConfirmDelete title={`Delete ${deleteTarget.name || 'this doctor'}?`} description={`Doctor record #${deleteTarget.id}`} busy={busy} onCancel={() => setDeleteTarget(null)} onConfirm={deleteDoctor} />}
    {(detail || detailLoading || detailError) && <DoctorDetails doctor={detail} loading={detailLoading} error={detailError} onClose={() => { setDetail(null); setDetailError(''); }} />}
  </div>;
}

function DoctorDetails({ doctor, loading, error, onClose }) {
  return <Modal title={doctor?.name || 'Doctor details'} subtitle={doctor ? `Provider record #${doctor.id}` : 'Loading provider profile'} onClose={onClose}>
    {loading ? <LoadingState label="Loading doctor record…" /> : error ? <ErrorState message={error} /> : <div className="detail-grid"><div className="detail-item"><span>Specialty</span><strong>{doctor?.specialty || 'Unspecified'}</strong></div><div className="detail-item"><span>Provider ID</span><strong>#{doctor?.id}</strong></div><div className="detail-note"><Users size={16} /><span>Patient relationships are provided by a separate API operation.</span><Link to="/relationships">Open care relationships</Link></div></div>}
  </Modal>;
}
