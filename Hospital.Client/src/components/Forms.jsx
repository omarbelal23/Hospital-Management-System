import { useEffect, useState } from 'react';
import { Modal } from './UI.jsx';

export function PatientForm({ patient, doctors, busy, doctorNotice, doctorsLoading, onClose, onSubmit }) {
  const [form, setForm] = useState({ name: '', age: '', gender: '', address: '', phoneNumber: '', doctorId: '' });
  const [errors, setErrors] = useState({});
  useEffect(() => {
    if (patient) setForm({ name: patient.name || '', age: String(patient.age ?? ''), gender: patient.gender || '', address: patient.address || '', phoneNumber: patient.phoneNumber || '', doctorId: patient.doctorId ? String(patient.doctorId) : '' });
  }, [patient]);

  function update(event) { setForm((value) => ({ ...value, [event.target.name]: event.target.value })); }
  function submit(event) {
    event.preventDefault();
    const nextErrors = {};
    if (form.name.trim().length < 2 || form.name.trim().length > 100) nextErrors.name = 'Enter a name between 2 and 100 characters.';
    const age = Number(form.age);
    if (form.age === '' || !Number.isInteger(age) || age < 0 || age > 130) nextErrors.age = 'Age must be a whole number from 0 to 130.';
    if (!form.gender.trim() || form.gender.trim().length > 30) nextErrors.gender = 'Gender is required (up to 30 characters).';
    if (form.address.length > 300) nextErrors.address = 'Address can be at most 300 characters.';
    if (form.phoneNumber && !/^\+?[0-9\s().-]{7,20}$/.test(form.phoneNumber.trim())) nextErrors.phoneNumber = 'Enter a valid phone number.';
    setErrors(nextErrors);
    if (Object.keys(nextErrors).length) return;
    onSubmit({ name: form.name.trim(), age, gender: form.gender.trim(), address: form.address.trim() || null, phoneNumber: form.phoneNumber.trim() || null, doctorId: form.doctorId ? Number(form.doctorId) : null });
  }

  return <Modal title={patient ? 'Edit patient' : 'Add patient'} subtitle="Patient fields follow the Hospital API write contract." onClose={onClose}>
    <form className="form-grid" onSubmit={submit} noValidate>
      <label className="field field-full"><span>Full name <b>*</b></span><input autoFocus name="name" value={form.name} onChange={update} maxLength="100" placeholder="e.g. Maya Thompson" />{errors.name && <small className="field-error">{errors.name}</small>}</label>
      <label className="field"><span>Age <b>*</b></span><input name="age" type="number" min="0" max="130" step="1" value={form.age} onChange={update} placeholder="Years" />{errors.age && <small className="field-error">{errors.age}</small>}</label>
      <label className="field"><span>Gender <b>*</b></span><input name="gender" value={form.gender} onChange={update} maxLength="30" placeholder="As recorded" />{errors.gender && <small className="field-error">{errors.gender}</small>}</label>
      <label className="field field-full"><span>Assigned doctor</span><select name="doctorId" value={form.doctorId} onChange={update}><option value="">No doctor assigned</option>{doctors.map((doctor) => <option key={doctor.id} value={doctor.id}>{doctor.name} · {doctor.specialty}</option>)}</select><small>Optional. Only doctors returned by the API are available.</small></label>
      {doctorsLoading && <div className="form-info field-full">Loading doctors for assignment…</div>}
      {doctorNotice && <div className="inline-modal-warning field-full">Doctor choices could not load: {doctorNotice}. You can still save without an assigned doctor.</div>}
      <label className="field field-full"><span>Phone number</span><input name="phoneNumber" type="tel" value={form.phoneNumber} onChange={update} maxLength="20" placeholder="+1 555 010 2020" />{errors.phoneNumber && <small className="field-error">{errors.phoneNumber}</small>}</label>
      <label className="field field-full"><span>Address</span><textarea name="address" value={form.address} onChange={update} maxLength="300" rows="3" placeholder="Street, city, postal code" />{errors.address && <small className="field-error">{errors.address}</small>}</label>
      <div className="form-actions field-full"><button type="button" className="button button-secondary" onClick={onClose} disabled={busy}>Cancel</button><button className="button button-primary" type="submit" disabled={busy}>{busy ? 'Saving…' : patient ? 'Save changes' : 'Create patient'}</button></div>
    </form>
  </Modal>;
}

export function DoctorForm({ doctor, busy, onClose, onSubmit }) {
  const [form, setForm] = useState({ name: '', specialty: '' });
  const [errors, setErrors] = useState({});
  useEffect(() => { if (doctor) setForm({ name: doctor.name || '', specialty: doctor.specialty || '' }); }, [doctor]);
  function update(event) { setForm((value) => ({ ...value, [event.target.name]: event.target.value })); }
  function submit(event) {
    event.preventDefault();
    const next = {};
    if (form.name.trim().length < 2 || form.name.trim().length > 100) next.name = 'Enter a name between 2 and 100 characters.';
    if (form.specialty.trim().length < 2 || form.specialty.trim().length > 100) next.specialty = 'Enter a specialty between 2 and 100 characters.';
    setErrors(next);
    if (!Object.keys(next).length) onSubmit({ name: form.name.trim(), specialty: form.specialty.trim() });
  }
  return <Modal title={doctor ? 'Edit doctor' : 'Add doctor'} subtitle="Name and specialty are required by the Hospital API." onClose={onClose}>
    <form className="form-grid" onSubmit={submit} noValidate>
      <label className="field field-full"><span>Full name <b>*</b></span><input autoFocus name="name" value={form.name} onChange={update} maxLength="100" placeholder="e.g. Dr. Elena Brooks" />{errors.name && <small className="field-error">{errors.name}</small>}</label>
      <label className="field field-full"><span>Specialty <b>*</b></span><input name="specialty" value={form.specialty} onChange={update} maxLength="100" placeholder="e.g. Cardiology" />{errors.specialty && <small className="field-error">{errors.specialty}</small>}</label>
      <div className="form-actions field-full"><button type="button" className="button button-secondary" onClick={onClose} disabled={busy}>Cancel</button><button className="button button-primary" type="submit" disabled={busy}>{busy ? 'Saving…' : doctor ? 'Save changes' : 'Create doctor'}</button></div>
    </form>
  </Modal>;
}

export function ConfirmDelete({ title, description, busy, onCancel, onConfirm }) {
  return <Modal title={title} subtitle={description} onClose={onCancel} width="small">
    <div className="confirm-delete"><p>This action will be sent to the hospital API and cannot be undone from this screen.</p><div className="form-actions"><button className="button button-secondary" onClick={onCancel} disabled={busy}>Cancel</button><button className="button button-danger" onClick={onConfirm} disabled={busy}>{busy ? 'Deleting…' : 'Delete record'}</button></div></div>
  </Modal>;
}
