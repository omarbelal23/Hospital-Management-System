import { useCallback, useEffect, useState } from 'react';
import { ArrowDownUp, ClipboardList, Eye, Pencil, Plus, RefreshCw, Search, Trash2, UserRound, Users } from 'lucide-react';
import { doctorsApi } from '../services/doctorsApi.js';
import { patientsApi } from '../services/patientsApi.js';
import { getApiError } from '../services/http.js';
import { useToast } from '../context/ToastContext.jsx';
import useDebouncedValue from '../hooks/useDebouncedValue.js';
import { EmptyState, ErrorState, LoadingState, Modal, PageTitle, Pagination, SearchBox } from '../components/UI.jsx';
import { ConfirmDelete, PatientForm } from '../components/Forms.jsx';

function initials(name = '') { return name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]).join('').toUpperCase() || '—'; }

export default function PatientsPage() {
  const [mode, setMode] = useState('all');
  const [search, setSearch] = useState('');
  const [page, setPage] = useState(1);
  const [records, setRecords] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [refreshKey, setRefreshKey] = useState(0);
  const [formPatient, setFormPatient] = useState(undefined);
  const [doctors, setDoctors] = useState([]);
  const [doctorError, setDoctorError] = useState('');
  const [doctorLoading, setDoctorLoading] = useState(true);
  const [detail, setDetail] = useState(null);
  const [detailError, setDetailError] = useState('');
  const [deleteTarget, setDeleteTarget] = useState(null);
  const [busy, setBusy] = useState(false);
  const [detailLoading, setDetailLoading] = useState(false);
  const notify = useToast();
  const debouncedSearch = useDebouncedValue(search);
  const pageSize = 10;

  useEffect(() => {
    const controller = new AbortController();
    const load = async () => {
      setLoading(true); setError('');
      try {
        let result;
        if (mode === 'adults') result = await patientsApi.adults(controller.signal);
        else if (mode === 'sorted') result = await patientsApi.sorted(controller.signal);
        else if (mode === 'search') result = await patientsApi.search(debouncedSearch.trim(), controller.signal);
        else result = await patientsApi.page(page, pageSize, controller.signal);
        if (!controller.signal.aborted) setRecords(Array.isArray(result) ? result : []);
      } catch (requestError) {
        if (!controller.signal.aborted) setError(getApiError(requestError));
      } finally { if (!controller.signal.aborted) setLoading(false); }
    };
    if (mode === 'search' && !debouncedSearch.trim()) { setRecords([]); setLoading(false); return () => controller.abort(); }
    load();
    return () => controller.abort();
  }, [mode, debouncedSearch, page, refreshKey]);

  useEffect(() => {
    const controller = new AbortController();
    doctorsApi.list(controller.signal).then((data) => {
      if (!controller.signal.aborted) { setDoctors(data); setDoctorError(''); }
    }).catch((requestError) => {
      if (!controller.signal.aborted) setDoctorError(getApiError(requestError));
    }).finally(() => { if (!controller.signal.aborted) setDoctorLoading(false); });
    return () => controller.abort();
  }, []);

  const refresh = useCallback(() => setRefreshKey((value) => value + 1), []);
  async function openForm(patient) {
    setFormPatient(patient || null);
  }
  async function openDetail(id) {
    setDetailLoading(true); setDetailError(''); setDetail(null);
    try { setDetail(await patientsApi.get(id)); }
    catch (requestError) { setDetailError(getApiError(requestError)); }
    finally { setDetailLoading(false); }
  }
  async function savePatient(payload) {
    setBusy(true);
    try {
      if (formPatient?.id) { await patientsApi.update(formPatient.id, payload); notify('Patient record updated.'); }
      else { await patientsApi.create(payload); notify('Patient record created.'); setPage(1); }
      setFormPatient(undefined); refresh();
    } catch (requestError) { notify(getApiError(requestError), 'error'); }
    finally { setBusy(false); }
  }
  async function deletePatient() {
    setBusy(true);
    try { await patientsApi.remove(deleteTarget.id); notify('Patient record deleted.'); setDeleteTarget(null); refresh(); }
    catch (requestError) { notify(getApiError(requestError), 'error'); }
    finally { setBusy(false); }
  }
  function chooseMode(value) { setMode(value); setPage(1); setSearch(''); }
  function updateSearch(value) { setSearch(value); setPage(1); setMode(value.trim() ? 'search' : 'all'); }
  const doctorById = new Map(doctors.map((doctor) => [doctor.id, doctor]));
  const modeLabel = { all: 'Page of patient records', adults: 'Patients aged 18 or older', sorted: 'Ordered by age, then name', search: `Search results for “${search.trim()}”` }[mode];

  return <div className="records-page">
    <PageTitle eyebrow="PATIENT CARE" title="Patient directory" description="Patient records and their assigned care team." action={<button className="button button-primary" onClick={() => openForm(null)}><Plus size={17} /> Add patient</button>} />
    <section className="surface-card records-card">
      <div className="records-toolbar">
        <div className="filter-tabs" role="tablist" aria-label="Patient views">
          <button role="tab" aria-selected={mode === 'all' || mode === 'search'} className={mode === 'all' || mode === 'search' ? 'filter-tab tab-active' : 'filter-tab'} onClick={() => chooseMode('all')}><Users size={15} /> All patients</button>
          <button role="tab" aria-selected={mode === 'adults'} className={mode === 'adults' ? 'filter-tab tab-active' : 'filter-tab'} onClick={() => chooseMode('adults')}><UserRound size={15} /> Adults · 18+</button>
          <button role="tab" aria-selected={mode === 'sorted'} className={mode === 'sorted' ? 'filter-tab tab-active' : 'filter-tab'} onClick={() => chooseMode('sorted')}><ArrowDownUp size={15} /> Age order</button>
        </div>
        <div className="toolbar-actions"><SearchBox value={search} onChange={updateSearch} placeholder="Search patients by name…" /><button className="icon-button refresh-button" onClick={refresh} title="Refresh records" aria-label="Refresh records"><RefreshCw size={16} /></button></div>
      </div>
      <div className="records-caption"><span>{modeLabel}</span><span className="live-caption"><i /> Live API</span></div>
      {error ? <div className="records-error"><ErrorState message={error} onRetry={refresh} /></div> : loading ? <LoadingState label="Loading patient records…" /> : records.length === 0 ? <EmptyState title={mode === 'search' ? 'No matching patients' : page > 1 && mode === 'all' ? 'No more records on this page' : 'No patient records found'} message={mode === 'search' ? 'Try another name or clear the search.' : 'The API returned no records for this view.'} icon={ClipboardList} action={mode !== 'all' ? <button className="button button-secondary button-small" onClick={() => chooseMode('all')}>Show all patients</button> : page > 1 ? <button className="button button-secondary button-small" onClick={() => setPage((value) => value - 1)}>Previous page</button> : null} /> : <>
        <div className="table-scroll"><table className="data-table"><thead><tr><th>Patient</th><th>Age</th><th>Gender</th><th>Assigned doctor</th><th>Phone</th><th className="actions-heading">Actions</th></tr></thead><tbody>{records.map((patient) => {
          const doctor = doctorById.get(patient.doctorId);
          return <tr key={patient.id}><td><div className="person-cell"><div className="avatar avatar-patient">{initials(patient.name)}</div><div><strong>{patient.name || 'Unnamed patient'}</strong><small>Record #{patient.id}</small></div></div></td><td><span className="age-cell">{patient.age}</span>{patient.age >= 18 && <span className="adult-marker">Adult</span>}</td><td>{patient.gender || '—'}</td><td>{doctor ? <div className="doctor-cell"><span className="doctor-cell-mark">{initials(doctor.name)}</span><span><strong>{doctor.name}</strong><small>{doctor.specialty}</small></span></div> : patient.doctorId ? <span className="muted-cell">Doctor #{patient.doctorId}</span> : <span className="muted-cell">Unassigned</span>}</td><td>{patient.phoneNumber || <span className="muted-cell">—</span>}</td><td><div className="row-actions"><button className="icon-button" title="View patient" aria-label={`View ${patient.name}`} onClick={() => openDetail(patient.id)}><Eye size={16} /></button><button className="icon-button" title="Edit patient" aria-label={`Edit ${patient.name}`} onClick={() => openForm(patient)}><Pencil size={15} /></button><button className="icon-button icon-danger" title="Delete patient" aria-label={`Delete ${patient.name}`} onClick={() => setDeleteTarget(patient)}><Trash2 size={15} /></button></div></td></tr>;
        })}</tbody></table></div>
        {mode === 'all' && <Pagination page={page} pageSize={pageSize} rowCount={records.length} onChange={setPage} />}
        {mode === 'search' && <div className="pagination-bar"><span>{records.length} result{records.length === 1 ? '' : 's'} · returned by name search</span><span className="pagination-hint">Search is provided by the API</span></div>}
        {mode === 'adults' && <div className="pagination-bar"><span>{records.length} adult patient{records.length === 1 ? '' : 's'}</span><span className="pagination-hint">Age ≥ 18 · API filter</span></div>}
        {mode === 'sorted' && <div className="pagination-bar"><span>{records.length} patient{records.length === 1 ? '' : 's'}</span><span className="pagination-hint">Age ascending · name ascending · API sort</span></div>}
      </>}
    </section>
    <div className="data-note"><ClipboardList size={15} /><span>Patient fields mirror the API response. Record creation dates are not provided by the backend.</span></div>

    {formPatient !== undefined && <PatientForm patient={formPatient} doctors={doctors} busy={busy} doctorNotice={doctorError} doctorsLoading={doctorLoading} onClose={() => setFormPatient(undefined)} onSubmit={savePatient} />}
    {deleteTarget && <ConfirmDelete title={`Delete ${deleteTarget.name || 'this patient'}?`} description={`Patient record #${deleteTarget.id}`} busy={busy} onCancel={() => setDeleteTarget(null)} onConfirm={deletePatient} />}
    {(detail || detailLoading || detailError) && <PatientDetails patient={detail} loading={detailLoading} error={detailError} doctors={doctors} onClose={() => { setDetail(null); setDetailError(''); }} />}
  </div>;
}

function PatientDetails({ patient, loading, error, doctors, onClose }) {
  if (loading) return <Modal title="Patient details" onClose={onClose}><LoadingState label="Loading patient record…" /></Modal>;
  if (error) return <Modal title="Patient details" onClose={onClose}><ErrorState message={error} /></Modal>;
  const doctor = doctors.find((item) => item.id === patient?.doctorId);
  return <Modal title={patient?.name || 'Patient details'} subtitle={`Patient record #${patient?.id}`} onClose={onClose}>
    <div className="detail-grid"><div className="detail-item"><span>Age</span><strong>{patient?.age ?? '—'} years</strong></div><div className="detail-item"><span>Gender</span><strong>{patient?.gender || '—'}</strong></div><div className="detail-item"><span>Phone number</span><strong>{patient?.phoneNumber || 'Not provided'}</strong></div><div className="detail-item"><span>Assigned doctor</span><strong>{doctor?.name || (patient?.doctorId ? `Doctor #${patient.doctorId}` : 'Unassigned')}</strong>{doctor && <small>{doctor.specialty}</small>}</div><div className="detail-item detail-full"><span>Address</span><strong>{patient?.address || 'Not provided'}</strong></div></div>
  </Modal>;
}
