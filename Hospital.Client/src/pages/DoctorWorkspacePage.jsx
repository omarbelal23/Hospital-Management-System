import { useCallback, useEffect, useState } from 'react';
import { CalendarDays, CheckCircle2, Clock3, RefreshCw, XCircle } from 'lucide-react';
import { Modal } from '../components/UI.jsx';
import { useToast } from '../context/ToastContext.jsx';
import { doctorPortalApi } from '../services/doctorPortalApi.js';
import { getApiError } from '../services/http.js';
import { Badge, EmptyState, ErrorState, LoadingState, StatCard } from '../components/UI.jsx';

const weekdays = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export default function DoctorWorkspacePage() {
  const [appointments, setAppointments] = useState(null);
  const [error, setError] = useState('');
  const [busyId, setBusyId] = useState(null);
  const [recording, setRecording] = useState(null);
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
  const pending = appointments.filter((item) => item.status === 'Pending').length;
  const confirmed = appointments.filter((item) => item.status === 'Confirmed').length;
  const completed = appointments.filter((item) => item.status === 'Completed').length;
  const sorted = [...appointments].sort((a, b) => new Date(a.startsAt) - new Date(b.startsAt));

  return <div className="admin-dashboard">
    {error && <ErrorState title="Appointment update failed" message={error} onRetry={() => setReload((value) => value + 1)} />}
    <div className="stats-grid">
      <StatCard label="Assigned appointments" value={appointments.length} note="Your schedule" icon={CalendarDays} tone="blue" />
      <StatCard label="Pending" value={pending} note="Awaiting your review" icon={Clock3} tone="amber" />
      <StatCard label="Confirmed" value={confirmed} note="Scheduled visits" icon={CheckCircle2} tone="teal" />
      <StatCard label="Completed" value={completed} note="Finished visits" icon={CheckCircle2} tone="violet" />
    </div>
    <DoctorAvailability />
    <section className="surface-card admin-table-card">
      <div className="card-heading"><div><div className="section-eyebrow">MY SCHEDULE</div><h2>Assigned appointments</h2><p>Only appointments assigned to your doctor account are shown.</p></div><button className="button button-secondary button-small" onClick={() => setReload((value) => value + 1)}><RefreshCw size={15} /> Refresh</button></div>
      {sorted.length ? <div className="table-scroll"><table className="data-table"><thead><tr><th>Patient</th><th>Date &amp; time</th><th>Reason</th><th>Status</th><th>Actions</th></tr></thead><tbody>
        {sorted.map((item) => <tr key={item.id}><td>{item.patientName || `Patient #${item.patientId}`}</td><td>{new Date(item.startsAt).toLocaleString()}</td><td>{item.reason || '—'}</td><td><Badge tone={item.status === 'Completed' ? 'green' : item.status === 'Cancelled' || item.status === 'Rejected' ? 'neutral' : 'blue'}>{item.status}</Badge></td><td><div className="admin-row-actions">
          {item.status === 'Pending' && <><button className="button button-secondary button-small" disabled={busyId === item.id} onClick={() => updateStatus(item.id, 'Confirmed')}>Confirm</button><button className="button button-secondary button-small" disabled={busyId === item.id} onClick={() => updateStatus(item.id, 'Rejected')}><XCircle size={14} /> Reject</button></>}
          {item.status === 'Confirmed' && <button className="button button-secondary button-small" disabled={busyId === item.id} onClick={() => updateStatus(item.id, 'Completed')}>Complete</button>}
          {item.status === 'Completed' && <button className="button button-secondary button-small" onClick={() => { setRecording(item); setRecordError(''); }}>Add visit record</button>}
          {item.status !== 'Completed' && !['Pending', 'Confirmed'].includes(item.status) && '—'}
        </div></td></tr>)}
      </tbody></table></div> : <EmptyState title="No assigned appointments" message="Appointments assigned to your account will appear here." icon={CalendarDays} />}
    </section>
    {recording && <Modal title="Add clinical visit record" subtitle={`${recording.patientName || `Patient #${recording.patientId}`} · ${new Date(recording.startsAt).toLocaleString()}`} onClose={() => setRecording(null)} width="large">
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
  </div>;
}

function DoctorAvailability() {
  const [rows, setRows] = useState([]); const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [notice, setNotice] = useState('');
  useEffect(() => { doctorPortalApi.availability().then((data) => setRows(weekdays.map((_, day) => data.find((row) => row.dayOfWeek === day) || { dayOfWeek: day, enabled: false, startsAtUtc: '09:00', endsAtUtc: '17:00' }))).catch((e) => setError(getApiError(e))); }, []);
  function change(day, key, value) { setRows((current) => current.map((row) => row.dayOfWeek === day ? { ...row, [key]: value } : row)); }
  async function save(event) { event.preventDefault(); setBusy(true); setError(''); setNotice(''); try { await doctorPortalApi.setAvailability(rows.filter((row) => row.enabled).map(({ dayOfWeek, startsAtUtc, endsAtUtc }) => ({ dayOfWeek, startsAtUtc: `${startsAtUtc}:00`, endsAtUtc: `${endsAtUtc}:00` }))); setNotice('Weekly availability saved.'); } catch (e) { setError(getApiError(e)); } finally { setBusy(false); } }
  async function timeOff(event) { event.preventDefault(); setBusy(true); setError(''); setNotice(''); const form = new FormData(event.currentTarget); try { await doctorPortalApi.addTimeOff({ startsAtUtc: new Date(form.get('starts')).toISOString(), endsAtUtc: new Date(form.get('ends')).toISOString(), reason: form.get('reason') || null }); event.currentTarget.reset(); setNotice('Unavailable period recorded.'); } catch (e) { setError(getApiError(e)); } finally { setBusy(false); } }
  return <section className="surface-card admin-table-card"><div className="card-heading"><div><div className="section-eyebrow">SCHEDULING</div><h2>My availability</h2><p>Working hours use UTC and appointments are offered in 30-minute slots.</p></div></div><form className="auth-form" onSubmit={save}>{rows.map((row) => <div className="portal-form-row" key={row.dayOfWeek}><label className="field"><span><input type="checkbox" checked={!!row.enabled} onChange={(e) => change(row.dayOfWeek, 'enabled', e.target.checked)} /> {weekdays[row.dayOfWeek]}</span></label><label className="field"><span>Start (UTC)</span><input type="time" step="1800" value={row.startsAtUtc.slice(0, 5)} disabled={!row.enabled} onChange={(e) => change(row.dayOfWeek, 'startsAtUtc', e.target.value)} /></label><label className="field"><span>End (UTC)</span><input type="time" step="1800" value={row.endsAtUtc.slice(0, 5)} disabled={!row.enabled} onChange={(e) => change(row.dayOfWeek, 'endsAtUtc', e.target.value)} /></label></div>)}{error && <div className="inline-error" role="alert">{error}</div>}{notice && <p className="form-info" role="status">{notice}</p>}<button className="button button-primary" disabled={busy}>{busy ? 'Saving…' : 'Save weekly hours'}</button></form><form className="auth-form" onSubmit={timeOff}><h3>Record unavailable period</h3><div className="portal-form-row"><label className="field"><span>Starts (local time)</span><input name="starts" type="datetime-local" required /></label><label className="field"><span>Ends (local time)</span><input name="ends" type="datetime-local" required /></label></div><label className="field"><span>Reason (optional)</span><input name="reason" maxLength="300" /></label><button className="button button-secondary" disabled={busy}>Save time off</button></form></section>;
}
