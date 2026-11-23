import { useEffect, useMemo, useState } from 'react';
import { Activity, ArrowDownRight, ArrowRight, ArrowUpRight, Heart, ShieldCheck, Stethoscope, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { doctorsApi } from '../services/doctorsApi.js';
import { patientsApi } from '../services/patientsApi.js';
import { getApiError } from '../services/http.js';
import { Badge, EmptyState, ErrorState, LoadingState, StatCard } from '../components/UI.jsx';

function initials(name = '') { return name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]).join('').toUpperCase() || '—'; }

export default function DashboardPage() {
  const [snapshot, setSnapshot] = useState(null);
  const [error, setError] = useState('');
  const [loading, setLoading] = useState(true);
  const [refreshKey, setRefreshKey] = useState(0);

  useEffect(() => {
    const controller = new AbortController();
    setLoading(true); setError('');
    Promise.all([
      patientsApi.list(controller.signal),
      doctorsApi.list(controller.signal),
      patientsApi.adults(controller.signal),
      doctorsApi.adultDoctors(controller.signal),
      doctorsApi.withPatients(controller.signal),
    ]).then(([patients, doctors, adults, doctorsWithAdults, linkedDoctors]) => {
      setSnapshot({ patients, doctors, adults, doctorsWithAdults, linkedDoctors });
    }).catch((requestError) => {
      if (!controller.signal.aborted) setError(getApiError(requestError));
    }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [refreshKey]);

  const specialties = useMemo(() => {
    if (!snapshot) return [];
    const counts = snapshot.doctors.reduce((map, doctor) => {
      const specialty = (doctor.specialty || 'Unspecified').trim();
      map.set(specialty, (map.get(specialty) || 0) + 1);
      return map;
    }, new Map());
    return [...counts].sort((a, b) => b[1] - a[1]).slice(0, 4);
  }, [snapshot]);

  if (loading && !snapshot) return <LoadingState label="Connecting to patient and doctor records…" />;
  if (error && !snapshot) return <ErrorState message={error} onRetry={() => setRefreshKey((key) => key + 1)} />;

  const patients = snapshot?.patients || [];
  const doctors = snapshot?.doctors || [];
  const adults = snapshot?.adults || [];
  const otherPatientCount = Math.max(0, patients.length - adults.length);
  const adultShare = patients.length ? Math.round((adults.length / patients.length) * 100) : 0;
  const coverage = doctors.length ? Math.round((snapshot.linkedDoctors.length / doctors.length) * 100) : 0;
  const maxSpecialty = Math.max(1, ...specialties.map(([, count]) => count));

  return <div className="dashboard-page">
    {error && <ErrorState title="Some dashboard data could not refresh" message={error} onRetry={() => setRefreshKey((key) => key + 1)} />}
    <div className="stats-grid">
      <StatCard label="Total patients" value={patients.length} note="Live directory count" icon={Users} tone="blue" footnote="Patient API" />
      <StatCard label="Total doctors" value={doctors.length} note="Clinical team" icon={Stethoscope} tone="violet" footnote="Doctor API" />
      <StatCard label="Adult patients" value={adults.length} note="Age 18 and over" icon={Activity} tone="teal" footnote="API filter" />
      <StatCard label="Doctors caring for adults" value={snapshot?.doctorsWithAdults?.length ?? '—'} note="Linked to adult patients" icon={Heart} tone="amber" footnote="API filter" />
    </div>

    <div className="dashboard-grid dashboard-grid-main">
      <section className="surface-card age-card">
        <div className="card-heading"><div><div className="section-eyebrow">PATIENT DEMOGRAPHICS</div><h2>Adult-patient split</h2><p>Compared with the API’s adult-patient filter response.</p></div><div className="mini-icon mini-icon-blue"><Activity size={18} /></div></div>
        {patients.length ? <>
          <div className="age-total"><strong>{patients.length.toLocaleString()}</strong><span>patient records</span></div>
          <div className="distribution-bar" aria-label={`${adults.length} records returned by the adult-patient filter out of ${patients.length} total records`}><span className="distribution-adult" style={{ width: `${adultShare}%` }} /><span className="distribution-young" style={{ width: `${100 - adultShare}%` }} /></div>
          <div className="distribution-legend"><div><span className="legend-dot dot-adult" /><div><strong>{adults.length.toLocaleString()}</strong><span>Adults · API filter</span></div></div><div><span className="legend-dot dot-young" /><div><strong>{otherPatientCount.toLocaleString()}</strong><span>Other records</span></div></div><Badge tone="blue">{adultShare}% adult-filtered</Badge></div>
        </> : <EmptyState title="No patient records yet" message="The API returned an empty patient directory." icon={Users} action={<Link to="/patients" className="text-link">Open patient directory <ArrowRight size={14} /></Link>} />}
      </section>

      <section className="surface-card coverage-card">
        <div className="card-heading"><div><div className="section-eyebrow">CARE NETWORK</div><h2>Doctor connections</h2><p>Doctors returned by the API relationship endpoint.</p></div><div className="mini-icon mini-icon-teal"><Heart size={18} /></div></div>
        <div className="coverage-main"><div className="coverage-ring" style={{ '--coverage': `${coverage}%` }}><div><strong>{coverage}%</strong><span>connected</span></div></div><div className="coverage-copy"><strong>{snapshot?.linkedDoctors?.length ?? 0} of {doctors.length}</strong><span>doctors have linked patients</span><small>{snapshot?.linkedDoctors?.reduce((sum, doctor) => sum + (doctor.patients?.length || 0), 0) || 0} patient links in relationship results</small></div></div>
        <Link to="/relationships" className="card-link">Explore care relationships <ArrowRight size={15} /></Link>
      </section>
    </div>

    <div className="dashboard-grid dashboard-grid-bottom">
      <section className="surface-card patient-overview-card">
        <div className="card-heading card-heading-tight"><div><div className="section-eyebrow">PATIENT DIRECTORY</div><h2>Patient overview</h2><p>Sample from the live directory · no creation timestamps are provided by the API.</p></div><Link to="/patients" className="button button-secondary button-small">View directory <ArrowRight size={14} /></Link></div>
        {patients.length ? <div className="table-scroll"><table className="data-table compact-table"><thead><tr><th>Patient</th><th>Age</th><th>Gender</th><th>Assigned doctor</th></tr></thead><tbody>{patients.slice(0, 5).map((patient) => {
          const doctor = doctors.find((item) => item.id === patient.doctorId);
          return <tr key={patient.id}><td><div className="person-cell"><div className="avatar avatar-patient">{initials(patient.name)}</div><div><strong>{patient.name || 'Unnamed patient'}</strong><small>Record #{patient.id}</small></div></div></td><td>{patient.age}</td><td>{patient.gender || '—'}</td><td>{doctor ? <span className="doctor-reference"><span className="reference-dot" />{doctor.name}</span> : <span className="muted-cell">Unassigned</span>}</td></tr>;
        })}</tbody></table></div> : <EmptyState title="Your patient list is clear" message="Patient records returned by the API will appear here." icon={Users} />}
      </section>

      <section className="surface-card specialty-card">
        <div className="card-heading"><div><div className="section-eyebrow">CLINICAL TEAM</div><h2>Specialty coverage</h2><p>Counts grouped from doctor records returned by the API.</p></div><div className="mini-icon mini-icon-violet"><Stethoscope size={18} /></div></div>
        {specialties.length ? <div className="specialty-list">{specialties.map(([name, count], index) => <div className="specialty-row" key={name}><div className="specialty-meta"><span>{name}</span><strong>{count}</strong></div><div className="specialty-track"><span style={{ width: `${Math.max(8, count / maxSpecialty * 100)}%` }} className={`specialty-fill specialty-fill-${index}`} /></div></div>)}</div> : <EmptyState title="No specialties to show" message="Add doctor records to see specialty coverage." icon={Stethoscope} />}
        <div className="specialty-footer"><span><span className="status-dot" /> Updated from live API data</span><Link to="/doctors">Team directory <ArrowUpRight size={14} /></Link></div>
      </section>
    </div>

    <div className="dashboard-footnote"><ShieldCheck size={15} /><span>All figures are returned by the Hospital API or directly derived from those responses. No sample records or synthetic statistics are shown.</span><button className="link-button" onClick={() => setRefreshKey((key) => key + 1)}><ArrowDownRight size={14} /> Refresh data</button></div>
  </div>;
}
