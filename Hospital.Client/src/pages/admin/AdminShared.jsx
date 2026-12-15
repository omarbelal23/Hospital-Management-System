import { AlertTriangle, ChevronLeft, ChevronRight, CircleHelp, Search } from 'lucide-react';
import { TableSkeleton } from '../../components/UI.jsx';

export function AdminTable({ columns, rows, empty = 'No records match these filters.', rowKey = 'id' }) {
  if (!rows?.length) return <div className="surface-card"><div className="admin-empty"><CircleHelp size={22} /><strong>No records found</strong><span>{empty}</span></div></div>;
  return <div className="surface-card admin-table-card"><div className="table-scroll"><table className="data-table"><thead><tr>{columns.map((column) => <th key={column.key} className={column.align === 'right' ? 'actions-heading' : undefined}>{column.label}</th>)}</tr></thead><tbody>
    {rows.map((row, index) => <tr key={row[rowKey] ?? index}>{columns.map((column) => <td key={column.key} data-label={column.label}>{column.render ? column.render(row) : row[column.key] ?? '—'}</td>)}</tr>)}
  </tbody></table></div></div>;
}

export function AdminPager({ page, pageSize, total, onChange }) {
  const pages = Math.max(1, Math.ceil(total / pageSize));
  return <div className="admin-pager"><span>{total.toLocaleString()} {total === 1 ? 'record' : 'records'} · Page {page} of {pages}</span><div><button className="button button-secondary button-small" disabled={page <= 1} onClick={() => onChange(page - 1)}><ChevronLeft size={15} /> Previous</button><button className="button button-secondary button-small" disabled={page >= pages} onClick={() => onChange(page + 1)}>Next <ChevronRight size={15} /></button></div></div>;
}

export function AdminSearch({ value, onChange, placeholder = 'Search records' }) {
  return <label className="admin-search"><Search size={16} /><input aria-label={placeholder} placeholder={placeholder} value={value} onChange={(event) => onChange(event.target.value)} /></label>;
}

export function AdminLoading() { return <TableSkeleton rows={5} />; }
export function AdminError({ message, retry }) { return <div className="error-state" role="alert"><div className="error-icon"><AlertTriangle size={18} /></div><div><strong>Unable to load this view</strong><p>{message}</p></div><button className="button button-secondary button-small" onClick={retry}>Retry</button></div>; }
export function AdminBadge({ active, label }) { return <span className={`badge ${active ? 'badge-green' : 'badge-neutral'}`}>{label || (active ? 'Active' : 'Inactive')}</span>; }
