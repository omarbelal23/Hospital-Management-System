import { AlertTriangle, ChevronLeft, ChevronRight, CircleHelp, LoaderCircle, Search, X } from 'lucide-react';

export function PageTitle({ eyebrow, title, description, action }) {
  return <div className="section-title-row"><div>{eyebrow && <div className="section-eyebrow">{eyebrow}</div>}<h2>{title}</h2>{description && <p>{description}</p>}</div>{action}</div>;
}

export function StatCard({ label, value, note, icon: Icon, tone = 'blue', footnote }) {
  return <article className="stat-card">
    <div className="stat-card-top"><span>{label}</span><div className={`stat-icon stat-icon-${tone}`}><Icon size={18} strokeWidth={1.9} /></div></div>
    <div className="stat-value">{value ?? '—'}</div>
    <div className="stat-foot"><span className={`stat-note stat-note-${tone}`}>{note}</span>{footnote && <span className="stat-footnote">{footnote}</span>}</div>
  </article>;
}

export function LoadingState({ label = 'Loading records…' }) {
  return <div className="loading-state" role="status"><LoaderCircle size={20} className="spin" /><span>{label}</span></div>;
}

export function TableSkeleton({ rows = 5 }) {
  return <div className="skeleton-table" role="status" aria-label="Loading records">
    {Array.from({ length: rows }).map((_, index) => <div className="skeleton-row" key={index}>
      <span className="skeleton" /><span className="skeleton" /><span className="skeleton" /><span className="skeleton" />
    </div>)}
  </div>;
}

export function StatsSkeleton({ cards = 4 }) {
  return <div className="skeleton-stats" role="status" aria-label="Loading metrics">
    {Array.from({ length: cards }).map((_, index) => <div className="skeleton-stat" key={index}><span className="skeleton" /><span className="skeleton" /></div>)}
  </div>;
}

export function ErrorState({ title = 'We couldn’t load this data', message, onRetry }) {
  return <div className="error-state" role="alert"><div className="error-icon"><AlertTriangle size={18} /></div><div><strong>{title}</strong><p>{message || 'Check your connection and try again.'}</p></div>{onRetry && <button className="button button-secondary button-small" onClick={onRetry}>Try again</button>}</div>;
}

export function EmptyState({ title, message, icon: Icon = CircleHelp, action }) {
  return <div className="empty-state"><div className="empty-icon"><Icon size={20} /></div><strong>{title}</strong><p>{message}</p>{action}</div>;
}

export function SearchBox({ value, onChange, placeholder = 'Search by name…' }) {
  return <label className="search-box"><Search size={16} /><input value={value} onChange={(event) => onChange(event.target.value)} placeholder={placeholder} aria-label={placeholder} />{value && <button type="button" className="search-clear" aria-label="Clear search" onClick={() => onChange('')}><X size={15} /></button>}</label>;
}

export function Pagination({ page, pageSize, rowCount, onChange }) {
  const hasNext = rowCount === pageSize;
  return <div className="pagination-bar">
    <span>Page <strong>{page}</strong><span className="pagination-hint"> · {pageSize} per page</span></span>
    <div className="pagination-actions">
      <button className="button button-secondary button-small" disabled={page <= 1} onClick={() => onChange(page - 1)}><ChevronLeft size={15} /> Previous</button>
      <button className="button button-secondary button-small" disabled={!hasNext} onClick={() => onChange(page + 1)}>Next <ChevronRight size={15} /></button>
    </div>
  </div>;
}

export function Modal({ title, subtitle, onClose, children, width = 'medium' }) {
  return <div className="modal-backdrop" role="presentation" onMouseDown={(event) => event.target === event.currentTarget && onClose()}>
    <section className={`modal-card modal-${width}`} role="dialog" aria-modal="true" aria-labelledby="modal-title">
      <div className="modal-heading"><div><h2 id="modal-title">{title}</h2>{subtitle && <p>{subtitle}</p>}</div><button className="icon-button" onClick={onClose} aria-label="Close dialog"><X size={19} /></button></div>
      {children}
    </section>
  </div>;
}

export function Badge({ children, tone = 'neutral' }) { return <span className={`badge badge-${tone}`}>{children}</span>; }
