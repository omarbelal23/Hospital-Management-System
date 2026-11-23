import { useEffect } from 'react';
import { useNavigate } from 'react-router-dom';
import AppRoutes from './routes/AppRoutes.jsx';

function ForbiddenRedirect() {
  const navigate = useNavigate();
  useEffect(() => {
    const redirect = () => navigate('/access-denied');
    window.addEventListener('hospital:forbidden', redirect);
    return () => window.removeEventListener('hospital:forbidden', redirect);
  }, [navigate]);
  return null;
}

export default function App() {
  return <><ForbiddenRedirect /><AppRoutes /></>;
}
