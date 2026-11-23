import { ShieldAlert, LogOut } from 'lucide-react';
import { useNavigate } from 'react-router-dom';
import { useAuth } from '../context/AuthContext.jsx';

export default function AccessDeniedPage() {
  const { user, signOut } = useAuth();
  const navigate = useNavigate();
  function logout() { signOut(); navigate('/login', { replace: true }); }
  return <div className="access-card" dir="rtl"><div className="access-emblem"><ShieldAlert size={24} /></div><div className="section-eyebrow">صلاحيات الحساب</div><h2>الـAPI رفضت فتح الصفحة</h2><p>الدور الموجود في رمز الدخول هو <strong>{user?.role || 'غير معروف'}</strong>. إدارة سجلات المرضى والأطباء تحتاج إلى دور <strong>Doctor</strong>. إذا كان من المفترض أن يكون لديك هذا الدور، اطلب من مسؤول النظام مراجعة صلاحية حسابك.</p><div className="access-actions"><button className="button button-secondary" onClick={logout}><LogOut size={16} /> تسجيل الخروج</button></div></div>;
}
