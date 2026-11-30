import { useEffect, useState } from 'react';
import { ArrowLeft, CalendarDays, Send, UserRoundCheck, UserRoundX } from 'lucide-react';
import { Link, useParams } from 'react-router-dom';
import { useToast } from '../../context/ToastContext.jsx';
import { adminApi } from '../../services/adminApi.js';
import { getApiError } from '../../services/http.js';
import { AdminBadge, AdminError, AdminLoading } from './AdminShared.jsx';

export default function AdminDoctorDetailPage() {
  const { id } = useParams(); const [doctor, setDoctor] = useState(null); const [error, setError] = useState(''); const [loading, setLoading] = useState(true); const [refresh, setRefresh] = useState(0); const toast = useToast();
  useEffect(() => { const c = new AbortController(); setLoading(true); adminApi.doctor(id, c.signal).then(setDoctor).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }).finally(() => { if (!c.signal.aborted) setLoading(false); }); return () => c.abort(); }, [id, refresh]);
  async function status() { try { await adminApi.setDoctorActive(doctor.id, !doctor.isActive); toast(`Doctor ${doctor.isActive ? 'deactivated' : 'activated'}.`); setRefresh((x) => x + 1); } catch (e) { toast(getApiError(e), 'error'); } }
  async function resend() { try { await adminApi.resendDoctorInvitation(doctor.id); toast('Doctor invitation sent.'); setRefresh((x) => x + 1); } catch (e) { toast(getApiError(e), 'error'); } }
  if (loading) return <AdminLoading />; if (error || !doctor) return <AdminError message={error || 'Doctor not found.'} retry={() => setRefresh((x) => x + 1)} />;
  const fields = [['Email', doctor.email], ['Phone', doctor.phoneNumber], ['Date of birth', doctor.dateOfBirth ? new Date(doctor.dateOfBirth).toLocaleDateString() : '—'], ['Gender', doctor.gender], ['Address', doctor.address], ['License', doctor.licenseNumber], ['Qualifications', doctor.qualifications], ['Experience', `${doctor.yearsOfExperience} years`], ['Consultation fee', doctor.consultationFee], ['Department', doctor.departmentName], ['Specialty', doctor.specialtyName], ['Appointments', doctor.appointmentCount], ['Employment status', doctor.employmentStatus]];
  return <div className="admin-page-stack"><Link className="back-link" to="/admin/doctors"><ArrowLeft size={15} /> Doctor directory</Link>
    <section className="surface-card admin-detail-card"><div className="admin-detail-heading"><div className="admin-doctor-avatar">{doctor.fullName.slice(0, 1)}</div><div><div className="section-eyebrow">DOCTOR PROFILE</div><h2>{doctor.fullName}</h2><div className="admin-badge-stack"><AdminBadge active={doctor.isActive} /><AdminBadge active={doctor.emailVerified} label={doctor.emailVerified ? 'Account activated' : 'Invitation pending'} /></div></div><div className="admin-detail-actions"><Link className="button button-secondary" to={`/admin/appointments?doctorId=${doctor.id}`}><CalendarDays size={15} /> Appointments</Link>{!doctor.emailVerified && <button className="button button-secondary" onClick={resend}><Send size={15} /> Resend invite</button>}<button className="button button-primary" onClick={status}>{doctor.isActive ? <UserRoundX size={15} /> : <UserRoundCheck size={15} />}{doctor.isActive ? 'Deactivate' : 'Activate'}</button></div></div>
      <div className="admin-detail-grid">{fields.map(([label, value]) => <div key={label}><span>{label}</span><strong>{value || '—'}</strong></div>)}</div>{doctor.biography && <div className="admin-detail-bio"><span>Biography</span><p>{doctor.biography}</p></div>}
    </section></div>;
}
