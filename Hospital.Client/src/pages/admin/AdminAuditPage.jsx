import { useEffect, useState } from 'react';
import useDebouncedValue from '../../hooks/useDebouncedValue.js';
import { adminApi } from '../../services/adminApi.js';
import { getApiError } from '../../services/http.js';
import { formatClinicDateTime } from '../../utils/clinicTime.js';
import { AdminError, AdminLoading, AdminPager, AdminSearch, AdminTable } from './AdminShared.jsx';

export default function AdminAuditPage() {
  const [page, setPage] = useState(1); const [search, setSearch] = useState(''); const debouncedSearch = useDebouncedValue(search, 250); const [from, setFrom] = useState(''); const [to, setTo] = useState('');
  const [data, setData] = useState(null); const [loading, setLoading] = useState(true); const [error, setError] = useState(''); const [reload, setReload] = useState(0);
  useEffect(() => { const c = new AbortController(); setLoading(true); setError(''); adminApi.auditLogs({ search: debouncedSearch || undefined, from: from || undefined, to: to || undefined, page, size: 25 }, c.signal)
    .then(setData).catch((e) => { if (!c.signal.aborted) setError(getApiError(e)); }).finally(() => { if (!c.signal.aborted) setLoading(false); }); return () => c.abort();
  }, [debouncedSearch, from, to, page, reload]);
  const columns = [
    { key: 'occurredAtUtc', label: 'Time', render: (r) => formatClinicDateTime(r.occurredAtUtc) },
    { key: 'action', label: 'Action', render: (r) => <strong>{r.action}</strong> },
    { key: 'entityType', label: 'Record', render: (r) => `${r.entityType} #${r.entityId}` },
    { key: 'actorUserId', label: 'Admin user' }, { key: 'actorRole', label: 'Role' },
    { key: 'safeMetadataJson', label: 'Safe details', render: (r) => { try { return Object.entries(JSON.parse(r.safeMetadataJson || '{}')).map(([key, value]) => `${key}: ${Array.isArray(value) ? value.join(', ') : value}`).join(' · ') || '—'; } catch { return '—'; } } },
    { key: 'ipAddress', label: 'Peer address', render: (r) => r.ipAddress || 'Not available' },
  ];
  return <div className="admin-page-stack"><div className="section-title-row"><div><div className="section-eyebrow">GOVERNANCE</div><h2>Admin audit log</h2><p>Append-only record of administrative changes. Sensitive account data is excluded.</p></div></div>
    <div className="surface-card admin-toolbar"><AdminSearch value={search} onChange={(v) => { setPage(1); setSearch(v); }} placeholder="Action, record type, record id" /><label className="admin-date-filter">From<input type="date" value={from} onChange={(e) => { setPage(1); setFrom(e.target.value); }} /></label><label className="admin-date-filter">To<input type="date" value={to} onChange={(e) => { setPage(1); setTo(e.target.value); }} /></label></div>
    {loading && !data ? <AdminLoading /> : error && !data ? <AdminError message={error} retry={() => setReload((x) => x + 1)} /> : <><AdminTable columns={columns} rows={data?.items} empty="No audit events match these filters." /><AdminPager page={page} pageSize={data?.pageSize || 25} total={data?.totalCount || 0} onChange={setPage} /></>}
  </div>;
}
