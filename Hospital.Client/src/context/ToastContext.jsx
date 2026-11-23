import { createContext, useCallback, useContext, useState } from 'react';
import { Check, CircleAlert, Info, X } from 'lucide-react';

const ToastContext = createContext(null);

export function ToastProvider({ children }) {
  const [toasts, setToasts] = useState([]);
  const remove = useCallback((id) => setToasts((items) => items.filter((item) => item.id !== id)), []);
  const notify = useCallback((message, type = 'success') => {
    const id = `${Date.now()}-${Math.random()}`;
    setToasts((items) => [...items, { id, message, type }]);
    window.setTimeout(() => remove(id), 4200);
  }, [remove]);

  const Icon = { success: Check, error: CircleAlert, info: Info };
  return (
    <ToastContext.Provider value={notify}>
      {children}
      <div className="toast-stack" aria-live="polite" aria-atomic="false">
        {toasts.map((toast) => {
          const ToastIcon = Icon[toast.type] || Info;
          return <div className={`toast toast-${toast.type}`} key={toast.id} role="status">
            <ToastIcon size={18} /> <span>{toast.message}</span>
            <button className="icon-button toast-close" onClick={() => remove(toast.id)} aria-label="Dismiss notification"><X size={15} /></button>
          </div>;
        })}
      </div>
    </ToastContext.Provider>
  );
}

export function useToast() { return useContext(ToastContext); }
