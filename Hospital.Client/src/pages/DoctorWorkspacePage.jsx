import { useCallback, useEffect, useState } from 'react';
import { CalendarDays, CheckCircle2, Clock3, FileText, FlaskConical, Pill, RefreshCw, XCircle } from 'lucide-react';
import { Modal } from '../components/UI.jsx';
import { useToast } from '../context/ToastContext.jsx';
import { doctorPortalApi } from '../services/doctorPortalApi.js';
import { getApiError } from '../services/http.js';
import { Badge, EmptyState, ErrorState, LoadingState, StatCard } from '../components/UI.jsx';
import { CLINIC_TIME_LABEL, clinicWallClockToUtcIso, formatClinicDate, formatClinicDateTime } from '../utils/clinicTime.js';

const weekdays = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export default function DoctorWorkspacePage() {
  const [appointments, setAppointments] = useState(null);
  const [error, setError] = useState('');
  const [busyId, setBusyId] = useState(null);
  const [recording, setRecording] = useState(null);
  const [chartPatientId, setChartPatientId] = useState(null);
  const [recordError, setRecordError] = useState('');
  const [recordBusy, setRecordBusy] = useState(false);
  const toast = useToast();
  const [reload, setReload] = useState(0);
  const load = useCallback(() => {
    let active = true;
    setError('');
    doctorPortalApi.appointments().then((rows) => { if (active) setAppointments(rows); })
      .catch((requestError) => { if (active) setError(getApiError(requestError)); });
    return () => { active = false; };
  }, []);
  useEffect(() => load(), [load, reload]);

  async function updateStatus(id, status) {
    setBusyId(id); setError('');
    try {
      await doctorPortalApi.updateAppointmentStatus(id, status);
      setAppointments((current) => current?.map((appointment) => appointment.id === id ? { ...appointment, status } : appointment));
    } catch (requestError) { setError(getApiError(requestError)); }
    finally { setBusyId(null); }
  }

  async function saveVisit(event) {
    event.preventDefault(); setRecordError(''); setRecordBusy(true);
    const form = new FormData(event.currentTarget);
    try {
      await doctorPortalApi.addMedicalRecord(recording.patientId, {
        recordType: form.get('recordType'), description: form.get('description'), diagnosis: form.get('diagnosis') || null,
        clinicalNotes: form.get('clinicalNotes') || null, treatmentPlan: form.get('treatmentPlan') || null,
        followUpRecommendation: form.get('followUpRecommendation') || null,
      });
      toast('Clinical visit record saved to the assigned patient chart.'); setRecording(null);
    } catch (requestError) { setRecordError(getApiError(requestError)); }
    finally { setRecordBusy(false); }
  }

  if (appointments === null && !error) return <LoadingState label="Loading your assigned appointments…" />;
  if (appointments === null && error) return <ErrorState message={error} onRetry={() => setReload((value) => value + 1)} />;
  const appointmentList = Array.isArray(appointments) ? appointments : [];
  const pending = appointmentList.filter((item) => item.status === 'Pending').length;
  const confirmed = appointmentList.filter((item) => item.status === 'Confirmed').length;
  const completed = appointmentList.filter((item) => item.status === 'Completed').length;
  const sorted = [...appointmentList].sort((a, b) => new Date(a.startsAt) - new Date(b.startsAt));

  return <div className="admin-dashboard">
    {error && <ErrorState title="Appointment update failed" message={error} onRetry={() => setReload((value) => value + 1)} />}
    <div className="stats-grid">
      <StatCard label="Assigned appointments" value={appointmentList.length} note="Your schedule" icon={CalendarDays} tone="blue" />
      <StatCard label="Pending" value={pending} note="Awaiting your review" icon={Clock3} tone="amber" />
      <StatCard label="Confirmed" value={confirmed} note="Scheduled visits" icon={CheckCircle2} tone="teal" />
      <StatCard label="Completed" value={completed} note="Finished visits" icon={CheckCircle2} tone="violet" />
    </div>
    <DoctorAvailability />
    <section className="surface-card admin-table-card">
      <div className="card-heading"><div><div className="section-eyebrow">MY SCHEDULE</div><h2>Assigned appointments</h2><p>Only appointments assigned to your doctor account are shown. Times are {CLINIC_TIME_LABEL}.</p></div><button className="button button-secondary button-small" onClick={() => setReload((value) => value + 1)}><RefreshCw size={15} /> Refresh</button></div>
      {sorted.length ? <div className="table-scroll"><table className="data-table"><thead><tr><th>Patient</th><th>Date &amp; time</th><th>Reason</th><th>Status</th><th>Actions</th></tr></thead><tbody>
        {sorted.map((item) => <tr key={item.id}><td data-label="Patient">{item.patientName || `Patient #${item.patientId}`}</td><td data-label="Date &amp; time">{formatClinicDateTime(item.startsAt)}</td><td data-label="Reason">{item.reason || '—'}</td><td data-label="Status"><Badge tone={item.status === 'Completed' ? 'green' : item.status === 'Cancelled' || item.status === 'Rejected' ? 'neutral' : 'blue'}>{item.status}</Badge></td><td data-label="Actions"><div className="admin-row-actions">
          <button className="button button-secondary button-small" onClick={() => setChartPatientId(item.patientId)}><FileText size={14} /> Open chart</button>
          {item.status === 'Pending' && <><button className="button button-secondary button-small" disabled={busyId === item.id} onClick={() => updateStatus(item.id, 'Confirmed')}>Confirm</button><button className="button button-secondary button-small" disabled={busyId === item.id} onClick={() => updateStatus(item.id, 'Rejected')}><XCircle size={14} /> Reject</button></>}
          {item.status === 'Confirmed' && <button className="button button-secondary button-small" disabled={busyId === item.id} onClick={() => updateStatus(item.id, 'Completed')}>Complete</button>}
          {item.status === 'Completed' && <button className="button button-secondary button-small" onClick={() => { setRecording(item); setRecordError(''); }}>Add visit record</button>}
        </div></td></tr>)}
      </tbody></table></div> : <EmptyState title="No assigned appointments" message="Appointments assigned to your account will appear here." icon={CalendarDays} />}
    </section>
    {recording && <Modal title="Add clinical visit record" subtitle={`${recording.patientName || `Patient #${recording.patientId}`} · ${formatClinicDateTime(recording.startsAt)}`} onClose={() => setRecording(null)} width="large">
      <form className="auth-form" onSubmit={saveVisit}>
        <label className="field"><span>Record type</span><select name="recordType" required><option>Visit</option><option>Follow-up</option><option>Consultation</option></select></label>
        <label className="field"><span>Visit summary</span><textarea name="description" required minLength="2" maxLength="2000" rows="3" /></label>
        <label className="field"><span>Diagnosis</span><input name="diagnosis" maxLength="500" /></label>
        <label className="field"><span>Clinical notes</span><textarea name="clinicalNotes" maxLength="3000" rows="4" /></label>
        <label className="field"><span>Treatment plan</span><textarea name="treatmentPlan" maxLength="2000" rows="3" /></label>
        <label className="field"><span>Follow-up recommendation</span><textarea name="followUpRecommendation" maxLength="1000" rows="2" /></label>
        {recordError && <div className="inline-error" role="alert">{recordError}</div>}
        <div className="form-actions"><button type="button" className="button button-secondary" onClick={() => setRecording(null)}>Cancel</button><button className="button button-primary" disabled={recordBusy}>{recordBusy ? 'Saving…' : 'Save to patient chart'}</button></div>
      </form>
    </Modal>}
    {chartPatientId && <PatientChartModal patientId={chartPatientId} onClose={() => setChartPatientId(null)} />}
  </div>;
}

function PatientChartModal({ patientId, onClose }) {
  const [chart, setChart] = useState(null);
  const [error, setError] = useState('');
  const [form, setForm] = useState(null);
  const toast = useToast();
  const load = useCallback(() => {
    setError('');
    doctorPortalApi.chart(patientId).then(setChart).catch((requestError) => setError(getApiError(requestError)));
  }, [patientId]);
  useEffect(() => { load(); }, [load]);
  const history = Array.isArray(chart?.medicalHistory) ? chart.medicalHistory : [];
  const prescriptions = Array.isArray(chart?.prescriptions) ? chart.prescriptions : [];
  const labs = Array.isArray(chart?.labResults) ? chart.labResults : [];
  const facts = Array.isArray(chart?.clinicalFacts) ? chart.clinicalFacts : [];
  const vitals = Array.isArray(chart?.vitalSigns) ? chart.vitalSigns : [];

  async function addPrescription(event) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    try {
      await doctorPortalApi.addPrescription(patientId, {
        medication: data.get('medication'), dosage: data.get('dosage'),
        frequency: data.get('frequency'), duration: data.get('duration'),
      });
      toast('Prescription added to the patient chart.'); setForm(null); load();
    } catch (requestError) { setError(getApiError(requestError)); }
  }

  async function addLabResult(event) {
    event.preventDefault();
    const data = new FormData(event.currentTarget);
    const file = data.get('file');
    if (!(file instanceof File) || file.size === 0) data.delete('file');
    try {
      await doctorPortalApi.addLabResult(patientId, data);
      toast('Laboratory result added to the patient chart.'); setForm(null); load();
    } catch (requestError) { setError(getApiError(requestError)); }
  }

  return <Modal title={chart ? `Patient chart · ${chart.name || `Patient #${patientId}`}` : 'Patient chart'} subtitle={chart ? `${chart.age} years · ${chart.gender || 'Gender not recorded'} · Blood type ${chart.bloodType || 'not recorded'}${chart.phoneNumber ? ` · ${chart.phoneNumber}` : ''}` : 'Loading the assigned patient chart.'} onClose={onClose} width="large">
    {error && <div className="inline-error" role="alert">{error}</div>}
    {!chart && !error && <LoadingState label="Loading patient chart…" />}
    {chart && <>
      <div className="form-actions chart-form-toggle">
        <button type="button" className="button button-secondary button-small" aria-expanded={form === 'prescription'} aria-controls="chart-prescription-form" onClick={() => setForm(form === 'prescription' ? null : 'prescription')}><Pill size={14} /> Add prescription</button>
        <button type="button" className="button button-secondary button-small" aria-expanded={form === 'lab'} aria-controls="chart-lab-form" onClick={() => setForm(form === 'lab' ? null : 'lab')}><FlaskConical size={14} /> Add lab result</button>
      </div>
      {form === 'prescription' && <form className="auth-form chart-entry-form" id="chart-prescription-form" onSubmit={addPrescription}>
        <div className="portal-form-row">
          <label className="field"><span>Medication</span><input name="medication" required maxLength="200" /></label>
          <label className="field"><span>Dosage</span><input name="dosage" required maxLength="100" placeholder="5 mg" /></label>
        </div>
        <div className="portal-form-row">
          <label className="field"><span>Frequency</span><input name="frequency" required maxLength="200" placeholder="Once daily" /></label>
          <label className="field"><span>Duration</span><input name="duration" required maxLength="100" placeholder="30 days" /></label>
        </div>
        <div className="form-actions"><button className="button button-secondary" type="button" onClick={() => setForm(null)}>Cancel</button><button className="button button-primary" type="submit">Save prescription</button></div>
      </form>}
      {form === 'lab' && <form className="auth-form chart-entry-form" id="chart-lab-form" onSubmit={addLabResult}>
        <label className="field"><span>Test name</span><input name="testName" required maxLength="200" placeholder="Complete blood count" /></label>
        <label className="field"><span>Result summary</span><textarea name="resultSummary" maxLength="2000" rows="2" /></label>
        <label className="field"><span>Status</span><select name="status" required><option>Available</option><option>Pending</option><option>Abnormal</option></select></label>
        <label className="field"><span>Result file (PDF, PNG or JPEG, up to 5 MB)</span><input name="file" type="file" accept="application/pdf,image/png,image/jpeg" /></label>
        <div className="form-actions"><button className="button button-secondary" type="button" onClick={() => setForm(null)}>Cancel</button><button className="button button-primary" type="submit">Save lab result</button></div>
      </form>}

      <h3>Medical history</h3>
      {history.length ? <div className="table-scroll chart-table-card"><table className="data-table"><thead><tr><th>Recorded</th><th>Type</th><th>Diagnosis</th><th>Recorded by</th></tr></thead><tbody>
        {history.map((row) => <tr key={row.id}><td data-label="Recorded">{formatClinicDate(row.recordedAt)}</td><td data-label="Type">{row.recordType}</td><td data-label="Diagnosis">{row.diagnosis || row.description}</td><td data-label="Recorded by">{row.doctorName || '—'}</td></tr>)}
      </tbody></table></div> : <p className="form-info">No visit records yet.</p>}

      <h3>Prescriptions</h3>
      {prescriptions.length ? <ul className="chart-list">{prescriptions.map((row) => <li key={row.id}><strong>{row.medication}</strong> · {row.dosage} · {row.frequency} · {row.duration}<small>{formatClinicDate(row.prescribedAt)} · {row.doctorName || '—'}</small></li>)}</ul> : <p className="form-info">No prescriptions yet.</p>}

      <h3>Laboratory results</h3>
      {labs.length ? <ul className="chart-list">{labs.map((row) => <li key={row.id}><strong>{row.testName}</strong> <Badge tone={row.status === 'Abnormal' ? 'red' : row.status === 'Pending' ? 'amber' : 'green'}>{row.status}</Badge><small>{formatClinicDate(row.resultDate)} · {row.resultSummary || 'No summary'}{row.hasFile ? ' · file attached' : ''}</small></li>)}</ul> : <p className="form-info">No laboratory results yet.</p>}

      <h3>Clinical notes and allergies</h3>
      {facts.length ? <ul className="chart-list">{facts.map((row) => <li key={row.id}><strong>{row.kind}</strong> · {row.name}{row.details ? ` · ${row.details}` : ''}<small>{formatClinicDate(row.recordedAtUtc)}</small></li>)}</ul> : <p className="form-info">Nothing recorded.</p>}

      <h3>Vital signs</h3>
      {vitals.length ? <ul className="chart-list">{vitals.map((row) => <li key={row.id}><strong>{row.temperatureCelsius ? `${row.temperatureCelsius} °C` : '—'}</strong> · pulse {row.pulseBpm ?? '—'} · BP {row.systolicMmHg ?? '—'}/{row.diastolicMmHg ?? '—'} · SpO₂ {row.oxygenSaturationPercent ?? '—'}%<small>{formatClinicDate(row.recordedAtUtc)}</small></li>)}</ul> : <p className="form-info">No vital signs recorded.</p>}
    </>}
  </Modal>;
}

function DoctorAvailability() {
  const [rows, setRows] = useState([]); const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [notice, setNotice] = useState('');
  useEffect(() => { doctorPortalApi.availability().then((data) => setRows(weekdays.map((_, day) => {
    const row = (Array.isArray(data) ? data : []).find((entry) => entry.dayOfWeek === day);
    return row ? { dayOfWeek: day, enabled: true, startsAt: row.startsAt.slice(0, 5), endsAt: row.endsAt.slice(0, 5) }
      : { dayOfWeek: day, enabled: false, startsAt: '09:00', endsAt: '17:00' };
  }))).catch((e) => setError(getApiError(e))); }, []);
  function change(day, key, value) { setRows((current) => current.map((row) => row.dayOfWeek === day ? { ...row, [key]: value } : row)); }
  async function save(event) { event.preventDefault(); setBusy(true); setError(''); setNotice(''); try { await doctorPortalApi.setAvailability(rows.filter((row) => row.enabled).map(({ dayOfWeek, startsAt, endsAt }) => ({ dayOfWeek, startsAt: `${startsAt}:00`, endsAt: `${endsAt}:00` }))); setNotice('Weekly availability saved.'); } catch (e) { setError(getApiError(e)); } finally { setBusy(false); } }
  async function timeOff(event) { event.preventDefault(); setBusy(true); setError(''); setNotice(''); const form = new FormData(event.currentTarget); try { await doctorPortalApi.addTimeOff({ startsAtUtc: clinicWallClockToUtcIso(form.get('starts')), endsAtUtc: clinicWallClockToUtcIso(form.get('ends')), reason: form.get('reason') || null }); event.currentTarget.reset(); setNotice('Unavailable period recorded.'); } catch (e) { setError(getApiError(e)); } finally { setBusy(false); } }
  return <section className="surface-card admin-table-card availability-card"><div className="card-heading"><div><div className="section-eyebrow">SCHEDULING</div><h2>My availability</h2><p>Working hours are {CLINIC_TIME_LABEL} and appointments are offered in 30-minute slots.</p></div></div><form className="auth-form" onSubmit={save}><div className="availability-list"><div className="availability-head" aria-hidden="true"><span>Day</span><span>Start (Cairo time)</span><span>End (Cairo time)</span></div>{rows.map((row) => <div className="availability-row" key={row.dayOfWeek}><label className="availability-day"><input type="checkbox" checked={!!row.enabled} onChange={(e) => change(row.dayOfWeek, 'enabled', e.target.checked)} /><span>{weekdays[row.dayOfWeek]}</span></label><input className="availability-input" type="time" step="1800" aria-label={`${weekdays[row.dayOfWeek]} start time`} value={row.startsAt} disabled={!row.enabled} onChange={(e) => change(row.dayOfWeek, 'startsAt', e.target.value)} /><input className="availability-input" type="time" step="1800" aria-label={`${weekdays[row.dayOfWeek]} end time`} value={row.endsAt} disabled={!row.enabled} onChange={(e) => change(row.dayOfWeek, 'endsAt', e.target.value)} /></div>)}</div>{error && <div className="inline-error" role="alert">{error}</div>}{notice && <p className="form-info" role="status">{notice}</p>}<button className="button button-primary" disabled={busy}>{busy ? 'Saving…' : 'Save weekly hours'}</button></form><form className="auth-form" onSubmit={timeOff}><h3>Record unavailable period</h3><div className="portal-form-row"><label className="field"><span>Starts</span><input name="starts" type="datetime-local" required /></label><label className="field"><span>Ends</span><input name="ends" type="datetime-local" required /></label></div><label className="field"><span>Reason (optional)</span><input name="reason" maxLength="300" /></label><button className="button button-secondary" disabled={busy}>Save time off</button></form></section>;
}
