import { useEffect, useState } from 'react';
import { ArrowRight, Network, Stethoscope, Users } from 'lucide-react';
import { Link } from 'react-router-dom';
import { doctorsApi } from '../services/doctorsApi.js';
import { getApiError } from '../services/http.js';
import { EmptyState, ErrorState, LoadingState, PageTitle } from '../components/UI.jsx';

function initials(name = '') { return name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]).join('').toUpperCase() || '—'; }

export default function RelationshipsPage() {
  const [doctors, setDoctors] = useState([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [refreshKey, setRefreshKey] = useState(0);
  useEffect(() => {
    const controller = new AbortController(); setLoading(true); setError('');
    doctorsApi.withPatients(controller.signal).then((data) => {
      if (!controller.signal.aborted) setDoctors(Array.isArray(data) ? data : []);
    }).catch((requestError) => {
      if (!controller.signal.aborted) setError(getApiError(requestError));
    }).finally(() => { if (!controller.signal.aborted) setLoading(false); });
    return () => controller.abort();
  }, [refreshKey]);

  const patientLinks = doctors.reduce((total, doctor) => total + (doctor.patients?.length || 0), 0);
  return <div className="relationships-page">
    <PageTitle eyebrow="CONNECTED CARE" title="Care relationships" description="The API returns doctors who have one or more patient records linked to them." action={<button className="button button-secondary" onClick={() => setRefreshKey((value) => value + 1)}><Network size={16} /> Refresh links</button>} />
    <div className="relationship-summary"><div className="relationship-summary-icon"><Network size={19} /></div><div><strong>{doctors.length}</strong><span>doctors with patient links</span></div><div className="relationship-summary-divider" /><div><strong>{patientLinks}</strong><span>patient entries in this response</span></div><div className="relationship-summary-note">These are response counts from the relationship endpoint, not a separate statistics API.</div></div>
    {error ? <ErrorState message={error} onRetry={() => setRefreshKey((value) => value + 1)} /> : loading ? <LoadingState label="Loading care relationships…" /> : doctors.length === 0 ? <EmptyState title="No linked care relationships" message="The API returned no doctors with patients. Add or assign patients to see the care network here." icon={Network} action={<Link to="/patients" className="text-link">Open patient directory <ArrowRight size={14} /></Link>} /> : <div className="relationship-grid">{doctors.map((doctor) => <article className="relationship-card" key={doctor.id}>
      <div className="relationship-card-head"><div className="doctor-relationship-avatar">{initials(doctor.name)}</div><div className="relationship-doctor"><strong>{doctor.name || 'Unnamed doctor'}</strong><span>{doctor.specialty || 'Specialty not recorded'}</span></div><span className="relationship-id">#{doctor.id}</span></div>
      <div className="relationship-card-divider" />
      <div className="relationship-patients-heading"><span>LINKED PATIENTS</span><span className="relationship-count"><Users size={14} /> {doctor.patients?.length || 0}</span></div>
      <div className="relationship-patients">{doctor.patients?.map((patient) => <div className="relationship-patient" key={patient.id}><div className="patient-small-avatar">{initials(patient.name)}</div><div className="relationship-patient-name"><strong>{patient.name || 'Unnamed patient'}</strong><span>Record #{patient.id}</span></div><span className="relationship-age">{patient.age} yrs</span></div>)}</div>
      {!doctor.patients?.length && <div className="relationship-no-patients">No patient records in the response.</div>}
      <Link to={`/doctors`} className="relationship-card-link">Open doctor directory <ArrowRight size={14} /></Link>
    </article>)}</div>}
    <div className="data-note"><Stethoscope size={15} /><span>Patient details here are limited to the API’s relationship DTO: ID, name, and age.</span></div>
  </div>;
}
