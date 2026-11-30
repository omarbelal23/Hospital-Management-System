import { useCallback, useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { patientPortalApi as api } from '../services/patientPortalApi.js';
import { getApiError } from '../services/http.js';
import { Badge, EmptyState, ErrorState, LoadingState } from '../components/UI.jsx';

const headings = {
  home: ['Patient overview', 'Your personal care information from the hospital API.'],
  profile: ['My profile', 'Manage your permitted contact and personal details.'],
  'clinical-profile': ['Medical profile', 'Review clinical information recorded by your care team.'],
  appointments: ['My appointments', 'Review requests, upcoming visits, and appointment history.'],
  book: ['Book an appointment', 'Choose a doctor and request a time. The doctor must confirm your request.'],
  history: ['Medical history', 'Clinical entries entered by your assigned care team.'],
  prescriptions: ['My prescriptions', 'Medication instructions recorded by your doctor.'],
  labs: ['Laboratory results', 'Results and files provided by your doctor.'],
  notifications: ['Notifications', 'Updates recorded by the hospital system.'],
};

export default function PatientPortalPage({ section = 'home' }) {
  const [data, setData] = useState(null); const [error, setError] = useState(''); const [busy, setBusy] = useState(false); const [version, setVersion] = useState(0); const [profileMissing, setProfileMissing] = useState(false); const navigate = useNavigate();
  const requestSequence = useRef(0);
  const load = useCallback(async () => {
    const requestId = ++requestSequence.current;
    setError(''); setData(null);
    try {
      const result = section === 'home' ? await api.dashboard() : section === 'profile' ? await api.profile() : section === 'clinical-profile' ? await api.clinicalProfile() : section === 'appointments' ? await api.appointments() : section === 'history' ? await api.history() : section === 'prescriptions' ? await api.prescriptions() : section === 'labs' ? await api.labs() : section === 'notifications' ? await api.notifications() : await api.doctors();
      if (requestId !== requestSequence.current) return;
      setData(result); setProfileMissing(false);
    } catch (e) {
      if (requestId !== requestSequence.current) return;
      if (section === 'profile' && e.response?.status === 404) { setProfileMissing(true); setData({}); }
      else if (e.response?.status === 404) { navigate('/patient/profile', { replace: true }); }
      else setError(getApiError(e));
    }
  }, [section, navigate]);
  useEffect(() => {
    load();
    return () => { requestSequence.current += 1; };
  }, [load, version]);
  const refresh = () => setVersion(v => v + 1);

  async function submitProfile(event) {
    event.preventDefault(); setBusy(true); setError('');
    const form = new FormData(event.currentTarget); const payload = { name: form.get('name'), dateOfBirth: form.get('dateOfBirth'), gender: form.get('gender'), address: form.get('address') || null, phoneNumber: form.get('phoneNumber') || null, emergencyContact: form.get('emergencyContact') || null };
    try { profileMissing ? await api.createProfile(payload) : await api.updateProfile(payload); setProfileMissing(false); refresh(); }
    catch (e) { setError(getApiError(e)); } finally { setBusy(false); }
  }

  async function bookAppointment(event) {
    event.preventDefault(); setBusy(true); setError(''); const form = new FormData(event.currentTarget);
    try { await api.book({ doctorId: Number(form.get('doctorId')), startsAt: new Date(form.get('startsAt')).toISOString(), reason: form.get('reason') || null }); navigate('/patient/appointments'); }
    catch (e) { setError(getApiError(e)); } finally { setBusy(false); }
  }

  async function cancel(id) { if (!window.confirm('Cancel this pending appointment request?')) return; try { await api.cancel(id); refresh(); } catch (e) { setError(getApiError(e)); } }
  async function markRead(id) { try { await api.markRead(id); refresh(); } catch (e) { setError(getApiError(e)); } }
  async function download(item) { try { const response = await api.downloadLab(item.id); const href = URL.createObjectURL(response.data); const anchor = document.createElement('a'); anchor.href = href; anchor.download = item.fileName || 'lab-result'; anchor.click(); URL.revokeObjectURL(href); } catch (e) { setError(getApiError(e)); } }

  const [title, description] = headings[section] || headings.home;
  return <>
    <section className="surface-card patient-portal-card"><div className="section-title-row"><div><div className="section-eyebrow">PATIENT SERVICES · LIVE API</div><h2>{title}</h2><p>{description}</p></div>{section === 'home' && <button className="button button-primary" onClick={() => navigate('/patient/book')}>Request an appointment</button>}</div>
      {error && <ErrorState message={error} onRetry={load} />}
      {!data && !error && <LoadingState label="Loading your records…" />}
      {data && section === 'home' && <Dashboard data={data} />}
      {data && section === 'profile' && <ProfileForm profile={data} missing={profileMissing} busy={busy} error={error} onSubmit={submitProfile} />}
      {data && section === 'clinical-profile' && <ClinicalProfile data={data} />}
      {data && section === 'appointments' && <Appointments items={data} onCancel={cancel} />}
      {data && section === 'book' && <BookForm doctors={data} busy={busy} error={error} onSubmit={bookAppointment} />}
      {data && section === 'history' && <RecordList items={data} empty="No medical history has been shared with your account." render={x => <><Badge>{x.recordType}</Badge><strong>{x.diagnosis || x.description}</strong>{x.description && x.diagnosis && <span>{x.description}</span>}{x.clinicalNotes && <span>{x.clinicalNotes}</span>}{x.treatmentPlan && <span><b>Treatment plan:</b> {x.treatmentPlan}</span>}{x.followUpRecommendation && <span><b>Follow-up:</b> {x.followUpRecommendation}</span>}<small>{date(x.recordedAt)} · Dr. {x.doctorName || 'Care team'}</small></>} />}
      {data && section === 'prescriptions' && <RecordList items={data} empty="No prescriptions are available." render={x => <><strong>{x.medication}</strong><span>{x.dosage} · {x.frequency} · {x.duration}</span><small>{date(x.prescribedAt)} · Dr. {x.doctorName || 'Care team'}</small></>} />}
      {data && section === 'labs' && <RecordList items={data} empty="No laboratory results are available." render={x => <><strong>{x.testName}</strong><Badge tone={x.status === 'Abnormal' ? 'red' : 'blue'}>{x.status}</Badge><span>{x.resultSummary || 'No summary provided'} · {date(x.resultDate)}</span>{x.hasFile && <button className="button button-secondary button-small" onClick={() => download(x)}>Download result</button>}</>} />}
      {data && section === 'notifications' && <RecordList items={data} empty="You have no notifications." render={x => <><strong>{x.title}</strong><span>{x.message}</span><small>{date(x.createdAt)} {x.readAt ? '· Read' : '· New'}</small>{!x.readAt && <button className="button button-secondary button-small" onClick={() => markRead(x.id)}>Mark as read</button>}</>} />}
    </section>
    <p className="portal-security-note">Your portal requests are scoped to the authenticated patient account. Medical records, prescriptions, and results are read-only for patients.</p>
  </>;
}

function Dashboard({ data }) {
  return <div className="patient-dashboard">
    <div className="patient-profile-summary"><div><span className="section-eyebrow">YOUR PROFILE</span><h3>{data.profile.name}</h3><p>{data.profile.age} years · {data.profile.gender} · {data.profile.phoneNumber || 'No phone number added'}</p>{data.profile.assignedDoctor && <p>Assigned doctor: Dr. {data.profile.assignedDoctor.name} · {data.profile.assignedDoctor.specialty}</p>}</div><a className="button button-secondary" href="/patient/profile">Edit profile</a></div>
    <div className="patient-stat-grid"><MiniStat label="Upcoming" value={data.upcomingAppointments?.length || 0} /><MiniStat label="Past visits" value={data.previousAppointments?.length || 0} /><MiniStat label="Latest prescriptions" value={data.prescriptions?.length || 0} /><MiniStat label="Unread notices" value={data.notifications?.length || 0} /></div>
    <div className="patient-dashboard-columns"><section><h3>Upcoming appointments</h3><RecordList items={data.upcomingAppointments || []} empty="No upcoming appointments." render={x => <><strong>{date(x.startsAt)}</strong><span>Dr. {x.doctorName} · {x.specialty}</span><Badge>{x.status}</Badge></>} /></section><section><h3>Latest prescriptions</h3><RecordList items={data.prescriptions || []} empty="No prescription records yet." render={x => <><strong>{x.medication}</strong><span>{x.dosage} · {x.frequency} · {x.duration}</span><small>{date(x.prescribedAt)}</small></>} /></section><section><h3>Recent medical entries</h3><RecordList items={data.medicalRecords || []} empty="No clinical entries yet." render={x => <><Badge>{x.recordType}</Badge><strong>{x.description}</strong><small>{date(x.recordedAt)}</small></>} /></section><section><h3>Latest lab results</h3><RecordList items={data.labResults || []} empty="No laboratory results yet." render={x => <><strong>{x.testName}</strong><Badge>{x.status}</Badge><small>{date(x.resultDate)}</small></>} /></section></div>
    {data.notifications?.length > 0 && <aside className="patient-notice">{data.notifications.length} unread notification{data.notifications.length === 1 ? '' : 's'} · <a href="/patient/notifications">View notifications</a></aside>}
  </div>;
}
function ClinicalProfile({ data }) {
  const facts = data.facts || [];
  const groups = ['Allergy', 'ChronicDisease', 'PreviousCondition', 'Surgery', 'CurrentMedication', 'FamilyHistory', 'ImportantNote'];
  const label = { Allergy: 'Allergies', ChronicDisease: 'Chronic diseases', PreviousCondition: 'Previous conditions', Surgery: 'Previous surgeries', CurrentMedication: 'Current medications', FamilyHistory: 'Family history', ImportantNote: 'Important notes' };
  return <div className="patient-clinical-profile">
    <div className="patient-clinical-summary"><span>Blood type</span><strong>{data.bloodType || 'Not recorded'}</strong><small>Recorded by your care team</small></div>
    <div className="patient-dashboard-columns">{groups.map((kind) => <section className="surface-card" key={kind}><h3>{label[kind]}</h3><RecordList items={facts.filter((fact) => fact.kind === kind)} empty={`No ${label[kind].toLowerCase()} have been recorded.`} render={(fact) => <><strong>{fact.name}</strong>{fact.details && <span>{fact.details}</span>}<small>{date(fact.recordedAtUtc)} · Dr. {fact.doctorName || 'Care team'}</small></>} /></section>)}</div>
    <section className="surface-card"><h3>Vital signs</h3><RecordList items={data.vitalSigns} empty="No vital signs have been recorded." render={(vital) => <><strong>{date(vital.recordedAtUtc)}</strong><span>{[[vital.temperatureCelsius, '°C'], [vital.pulseBpm, 'bpm'], [vital.systolicMmHg && vital.diastolicMmHg ? `${vital.systolicMmHg}/${vital.diastolicMmHg}` : null, 'mmHg'], [vital.respiratoryRate, 'breaths/min'], [vital.weightKg, 'kg'], [vital.heightCm, 'cm'], [vital.oxygenSaturationPercent, '% O₂']].filter(([value]) => value != null).map(([value, unit]) => `${value} ${unit}`).join(' · ')}</span><small>Recorded by Dr. {vital.doctorName || 'Care team'}</small></>} /></section>
    <p className="form-info">Medical details are read-only in the patient portal. Ask your care team to correct clinical information.</p>
  </div>;
}
function MiniStat({ label, value }) { return <div className="patient-mini-stat"><span>{label}</span><strong>{value}</strong></div>; }
function RecordList({ items, empty, render }) { if (!items?.length) return <EmptyState title="Nothing to show yet" message={empty} />; return <div className="patient-list">{items.map(item => <article className="patient-list-item" key={item.id}>{render(item)}</article>)}</div>; }
function ProfileForm({ profile = {}, missing, busy, error, onSubmit }) { return <form className="auth-form patient-profile-form" onSubmit={onSubmit}><p className="form-info">{missing ? 'Create your patient profile. This securely links it to your signed-in account.' : 'You can edit personal/contact information. Clinical history is recorded separately by your care team.'}</p>{profile.email && <label className="field"><span>Account email</span><input type="email" value={profile.email} readOnly /></label>}<label className="field"><span>Full name</span><input name="name" required minLength="2" maxLength="100" defaultValue={profile.name || ''} /></label><div className="portal-form-row"><label className="field"><span>Date of birth</span><input name="dateOfBirth" type="date" required max={new Date().toISOString().slice(0, 10)} defaultValue={profile.dateOfBirth?.slice(0, 10) || ''} /></label><label className="field"><span>Gender</span><input name="gender" required maxLength="30" defaultValue={profile.gender || ''} /></label></div><label className="field"><span>Phone</span><input name="phoneNumber" type="tel" maxLength="30" defaultValue={profile.phoneNumber || ''} /></label><label className="field"><span>Address</span><input name="address" maxLength="300" defaultValue={profile.address || ''} /></label><label className="field"><span>Emergency contact</span><input name="emergencyContact" maxLength="150" defaultValue={profile.emergencyContact || ''} /></label>{profile.registeredAtUtc && <p className="form-info">Registered {new Date(profile.registeredAtUtc).toLocaleDateString()} · Patient record #{profile.id}</p>}{error && <div className="inline-error">{error}</div>}<button className="button button-primary" disabled={busy}>{busy ? 'Saving…' : missing ? 'Create patient profile' : 'Save profile'}</button></form>; }
function Appointments({ items, onCancel }) { return <RecordList items={items} empty="Your appointment history will appear here." render={x => <><strong>Dr. {x.doctorName} · {x.specialty}</strong><Badge tone={x.status === 'Confirmed' ? 'green' : x.status === 'Rejected' ? 'red' : 'blue'}>{x.status}</Badge><span>{date(x.startsAt)}{x.reason ? ` · ${x.reason}` : ''}</span>{x.status === 'Pending' && new Date(x.startsAt) > new Date() && <button className="button button-danger button-small" onClick={() => onCancel(x.id)}>Cancel request</button>}</>} />; }
function BookForm({ doctors, busy, error, onSubmit }) {
  const [doctorId, setDoctorId] = useState(''); const [day, setDay] = useState(''); const [slots, setSlots] = useState([]); const [loading, setLoading] = useState(false); const [slotError, setSlotError] = useState('');
  useEffect(() => { let active = true; setSlots([]); setSlotError(''); if (!doctorId || !day) return () => { active = false; }; setLoading(true); api.availableSlots(doctorId, day).then((rows) => { if (active) setSlots(rows); }).catch((e) => { if (active) setSlotError(getApiError(e)); }).finally(() => { if (active) setLoading(false); }); return () => { active = false; }; }, [doctorId, day]);
  return <form className="auth-form patient-profile-form" onSubmit={onSubmit}><label className="field"><span>Doctor / specialty</span><select name="doctorId" required value={doctorId} onChange={(e) => setDoctorId(e.target.value)}><option value="" disabled>Select a doctor</option>{doctors.map(d => <option key={d.id} value={d.id}>{d.name} · {d.specialty}</option>)}</select></label><label className="field"><span>Date</span><input type="date" required min={new Date().toISOString().slice(0, 10)} value={day} onChange={(e) => setDay(e.target.value)} /></label><label className="field"><span>Available appointment time (UTC)</span><select name="startsAt" required defaultValue="" disabled={loading || slots.length === 0}><option value="" disabled>{loading ? 'Loading available times…' : slots.length ? 'Select a time' : 'No available times on this date'}</option>{slots.map((slot) => <option key={slot.startsAtUtc} value={slot.startsAtUtc}>{new Intl.DateTimeFormat(undefined, { timeStyle: 'short', timeZone: 'UTC' }).format(new Date(slot.startsAtUtc))}</option>)}</select></label><label className="field"><span>Reason for visit (optional)</span><textarea name="reason" maxLength="1000" rows="3" /></label><p className="form-info">Appointments are offered in 30-minute UTC slots and remain pending until the doctor confirms them. Availability is rechecked when you submit.</p>{(error || slotError) && <div className="inline-error">{error || slotError}</div>}<button className="button button-primary" disabled={busy || loading || slots.length === 0}>{busy ? 'Requesting…' : 'Request appointment'}</button></form>;
}
function date(value) { return value ? new Intl.DateTimeFormat(undefined, { dateStyle: 'medium', timeStyle: 'short' }).format(new Date(value)) : '—'; }
