import { AlertTriangle, ChevronLeft, ChevronRight, CircleHelp, LoaderCircle, Search } from 'lucide-react';

export function AdminTable({ columns, rows, empty = 'No records match these filters.', rowKey = 'id' }) {
  if (!rows?.length) return <div className="surface-card"><div className="admin-empty"><CircleHelp size={24} /><strong>No records found</strong><span>{empty}</span></div></div>;
  return <div className="surface-card admin-table-card"><div className="table-scroll"><table className="data-table"><thead><tr>{columns.map((column) => <th key={column.key}>{column.label}</th>)}</tr></thead><tbody>
    {rows.map((row, index) => <tr key={row[rowKey] ?? index}>{columns.map((column) => <td key={column.key}>{column.render ? column.render(row) : row[column.key] ?? '—'}</td>)}</tr>)}
  </tbody></table></div></div>;
}

export function AdminPager({ page, pageSize, total, onChange }) {
  const pages = Math.max(1, Math.ceil(total / pageSize));
  return <div className="admin-pager"><span>{total.toLocaleString()} records · Page {page} of {pages}</span><div><button className="button button-secondary button-small" disabled={page <= 1} onClick={() => onChange(page - 1)}><ChevronLeft size={15} /> Previous</button><button className="button button-secondary button-small" disabled={page >= pages} onClick={() => onChange(page + 1)}>Next <ChevronRight size={15} /></button></div></div>;
}

export function AdminSearch({ value, onChange, placeholder = 'Search records' }) {
  return <label className="admin-search"><Search size={16} /><input aria-label={placeholder} placeholder={placeholder} value={value} onChange={(event) => onChange(event.target.value)} /></label>;
}

export function AdminLoading() { return <div className="loading-state"><LoaderCircle size={20} className="spin" /> Loading administrative data…</div>; }
export function AdminError({ message, retry }) { return <div className="error-state"><AlertTriangle size={20} /><div><strong>Unable to load this view</strong><p>{message}</p></div><button className="button button-secondary button-small" onClick={retry}>Retry</button></div>; }
export function AdminBadge({ active, label }) { return <span className={`badge ${active ? 'badge-green' : 'badge-neutral'}`}>{label || (active ? 'Active' : 'Inactive')}</span>; }
