import { useCallback, useEffect, useRef, useState, type FormEvent } from 'react';
import { api, ApiFailure, type Equipment, type Reservation, type Status, type User } from './api';

type View = 'catalog' | 'reservations';
const statuses: Record<Status, string> = {
  Reserved: 'Awaiting pickup', CheckedOut: 'Checked out', Returned: 'Returned', Cancelled: 'Cancelled'
};
const dateTime = (value: string) => new Date(/(?:Z|[+-]\d{2}:\d{2})$/.test(value) ? value : `${value}Z`).toLocaleString();
const errorText = (error: unknown) => error instanceof Error ? error.message : 'Something went wrong. Please try again.';
const reservationPath = (actor: User) => actor.role === 'Staff' ? '/staff/reservations' : '/reservations/mine';

function Pagination({ total, page, size, onPage, onSize }: {
  total: number; page: number; size: number; onPage: (page: number) => void; onSize: (size: number) => void;
}) {
  const pages = Math.max(1, Math.ceil(total / size));
  return <nav className="pagination" aria-label="Pagination">
    <span role="status">{total ? `${(page - 1) * size + 1}–${Math.min(page * size, total)} of ${total}` : '0 results'}</span>
    <label>Per page <select value={size} onChange={e => onSize(Number(e.target.value))}>
      {[5, 10, 20].map(n => <option key={n}>{n}</option>)}
    </select></label>
    <div className="page-controls">
      <button className="secondary" disabled={page === 1} onClick={() => onPage(page - 1)} aria-label="Previous page">← Previous</button>
      <span>Page {page} of {pages}</span>
      <button className="secondary" disabled={page >= pages} onClick={() => onPage(page + 1)} aria-label="Next page">Next →</button>
    </div>
  </nav>;
}

export default function App() {
  const [user, setUser] = useState<User | null>(null);
  const [checking, setChecking] = useState(true);
  const [view, setView] = useState<View>('catalog');
  const [items, setItems] = useState<Equipment[]>([]);
  const [reservations, setReservations] = useState<Reservation[]>([]);
  const [search, setSearch] = useState('');
  const [category, setCategory] = useState('');
  const [availableOnly, setAvailableOnly] = useState(false);
  const [status, setStatus] = useState('');
  const [lendingSearch, setLendingSearch] = useState('');
  const [catalogPage, setCatalogPage] = useState(1);
  const [reservationPage, setReservationPage] = useState(1);
  const [pageSize, setPageSize] = useState(5);
  const [loading, setLoading] = useState(true);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState('');
  const [loadError, setLoadError] = useState('');
  const [notice, setNotice] = useState('');
  const [loginError, setLoginError] = useState('');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const requestVersion = useRef(0);
  const emailInput = useRef<HTMLInputElement>(null);

  const refresh = useCallback(async (actor: User | null) => {
    const version = ++requestVersion.current;
    setLoading(true);
    setLoadError('');
    const results = await Promise.allSettled([
      api.get<Equipment[]>('/equipment'),
      actor ? api.get<Reservation[]>(reservationPath(actor)) : Promise.resolve([] as Reservation[])
    ]);
    if (version !== requestVersion.current) return;
    setItems(results[0].status === 'fulfilled' ? results[0].value : []);
    setReservations(results[1].status === 'fulfilled' ? results[1].value : []);
    const failed = results.find(result => result.status === 'rejected');
    if (failed?.status === 'rejected') setLoadError(`Could not refresh the lists. ${errorText(failed.reason)}`);
    setLoading(false);
  }, []);

  useEffect(() => {
    let active = true;
    async function start() {
      const [session, catalog] = await Promise.allSettled([
        api.get<User>('/auth/me'), api.get<Equipment[]>('/equipment')
      ]);
      if (!active) return;
      if (catalog.status === 'fulfilled') setItems(catalog.value);
      else setLoadError('Could not load equipment. Check the connection and try Refresh.');
      if (session.status === 'fulfilled') {
        setUser(session.value);
        if (session.value.role === 'Staff') setView('reservations');
        try {
          const records = await api.get<Reservation[]>(reservationPath(session.value));
          if (active) setReservations(records);
        } catch (e) { if (active) setLoadError(`Could not load reservations. ${errorText(e)}`); }
      } else if (!(session.reason instanceof ApiFailure && session.reason.status === 401)) {
        setError('Could not check your session. You can try signing in again.');
      }
      if (active) { setChecking(false); setLoading(false); }
    }
    void start();
    return () => { active = false; requestVersion.current++; };
  }, []);

  async function signIn(event: FormEvent) {
    event.preventDefault(); setBusy(true); setLoginError(''); setError(''); setNotice('');
    try {
      const actor = await api.post<User>('/auth/login', { email, password });
      setUser(actor); setPassword(''); setStatus(''); setLendingSearch(''); setReservationPage(1);
      setView(actor.role === 'Staff' ? 'reservations' : 'catalog');
      setNotice(`Welcome, ${actor.displayName}.`);
      await refresh(actor);
    } catch (e) { setLoginError(errorText(e)); }
    finally { setBusy(false); }
  }

  async function signOut() {
    setBusy(true); setError('');
    try {
      await api.post('/auth/logout');
      setUser(null); setReservations([]); setView('catalog'); setNotice('You are signed out.');
      setStatus(''); setLendingSearch(''); setReservationPage(1);
      await refresh(null);
    } catch (e) { setError(errorText(e)); }
    finally { setBusy(false); }
  }

  async function act(path: string, message: string, data?: unknown) {
    setBusy(true); setError(''); setNotice('');
    try { await api.post<Reservation>(path, data); setNotice(message); }
    catch (e) { setError(errorText(e)); }
    finally { await refresh(user); setBusy(false); }
  }

  const categories = [...new Set(items.map(item => item.category))].sort();
  const filteredItems = items.filter(item => item.name.toLowerCase().includes(search.trim().toLowerCase()) &&
    (!category || item.category === category) && (!availableOnly || item.available));
  const lendingTerm = lendingSearch.trim().toLowerCase();
  const filteredReservations = reservations.filter(record =>
    (!status || record.status === status) &&
    (user?.role !== 'Staff' || !lendingTerm ||
      [record.studentName, record.equipmentName, record.assetCode]
        .some(value => value.toLowerCase().includes(lendingTerm))));
  const isCatalog = view === 'catalog';
  const total = isCatalog ? filteredItems.length : filteredReservations.length;
  const requestedPage = isCatalog ? catalogPage : reservationPage;
  const page = Math.min(requestedPage, Math.max(1, Math.ceil(total / pageSize)));
  const start = (page - 1) * pageSize;
  const disabled = busy || loading || checking;
  const activeCount = reservations.filter(record => record.status === 'Reserved' || record.status === 'CheckedOut').length;

  function resetFilters() { setSearch(''); setCategory(''); setAvailableOnly(false); setCatalogPage(1); }

  return <div className="app">
    <a className="skip-link" href="#main">Skip to content</a>
    <header className="topbar"><div className="header-inner">
      <a className="brand" href="#main" aria-label="CELD home"><span className="brand-mark" aria-hidden="true">C.</span><span>CELD<small>Campus Equipment Lending Desk</small></span></a>
      <div className="account">{user ? <><span>{user.displayName}<small>{user.role}</small></span>
        <button className="secondary" disabled={disabled} onClick={() => void signOut()}>Sign out</button></> : <span className="public-label">Open campus catalog</span>}</div>
    </div></header>

    <main id="main" className="layout">
      <section className="intro"><div><p className="eyebrow">BORROW. CREATE. RETURN.</p>
        <h1>Your next project starts here.</h1><p>Find what you need. Reserve it. Pick it up at the lending desk.</p></div>
        <div className="availability"><strong>{loading ? '—' : items.filter(item => item.available).length}</strong><span>items ready<br/>to borrow</span></div>
      </section>

      {!user && <section className="signin-panel" aria-labelledby="signin-heading">
        <div><h2 id="signin-heading">Sign in to borrow</h2><p>Students reserve equipment. Staff manage pickup and return.</p></div>
        <form onSubmit={signIn} className="signin-form">
          <label>Email<input ref={emailInput} type="email" autoComplete="username" required value={email} onChange={e => setEmail(e.target.value)} placeholder="you@celd.local" disabled={checking || busy}/></label>
          <label>Password<input type="password" autoComplete="current-password" required value={password} onChange={e => setPassword(e.target.value)} disabled={checking || busy}/></label>
          <button disabled={checking || busy}>{checking ? 'Checking session…' : busy ? 'Signing in…' : 'Sign in'}</button>
          {loginError && <p className="login-error" role="alert">{loginError}</p>}
        </form>
      </section>}

      <div className="feedback" aria-live="polite">{notice && <p className="notice" role="status">{notice}</p>}
        {error && <p className="error" role="alert">{error}</p>}
        {loadError && <p className="error" role="alert">{loadError}</p>}
      </div>

      <section className="workspace" aria-label="Lending workspace">
        <div className="workspace-header"><nav className="tabs" aria-label="Main navigation">
          <button aria-current={isCatalog ? 'page' : undefined} onClick={() => setView('catalog')}>Equipment</button>
          {user && <button aria-current={!isCatalog ? 'page' : undefined} onClick={() => setView('reservations')}>
            {user.role === 'Staff' ? 'Lending desk' : 'My reservations'} <span className="count">{activeCount}</span>
          </button>}
        </nav><button className="text-button" disabled={disabled} onClick={() => void refresh(user)}>{loading ? 'Refreshing…' : '↻ Refresh'}</button></div>

        {isCatalog ? <>
          <div className="filters"><label className="search">Search equipment<input type="search" placeholder="Try laptop, camera, microphone…" value={search} onChange={e => { setSearch(e.target.value); setCatalogPage(1); }}/></label>
            <label>Category<select value={category} onChange={e => { setCategory(e.target.value); setCatalogPage(1); }}><option value="">All categories</option>{categories.map(value => <option key={value}>{value}</option>)}</select></label>
            <label className="checkbox"><input type="checkbox" checked={availableOnly} onChange={e => { setAvailableOnly(e.target.checked); setCatalogPage(1); }}/>Available only</label>
          </div>
          <div className="list-heading"><h2>Equipment catalog</h2><span>{filteredItems.length} matching items</span></div>
          {loading ? <p className="empty" role="status">Loading equipment…</p> : loadError && items.length === 0 ? <p className="empty">Equipment is unavailable right now. Use Refresh to try again.</p> : filteredItems.length === 0 ? <div className="empty"><h3>No equipment found</h3><p>Try another name or clear your filters.</p><button className="secondary" onClick={resetFilters}>Clear filters</button></div> :
            <div className="equipment-list">{filteredItems.slice(start, start + pageSize).map(item => <article className="equipment-card" key={item.id}>
              <div className="item-icon" aria-hidden="true">{item.category === 'Computers' ? 'PC' : item.category === 'Cameras' ? 'CAM' : item.category === 'Audio' ? 'MIC' : 'AV'}</div>
              <div className="item-content"><p className="item-meta">{item.category} <span> / {item.assetCode}</span></p><h3>{item.name}</h3><p className="description">{item.description}</p></div>
              <div className="item-actions"><span className={`badge ${item.available ? 'available' : 'unavailable'}`}><span aria-hidden="true">● </span>{item.available ? 'Available' : 'In use'}</span>
                {user?.role === 'Student' ? <button disabled={disabled || !item.available} aria-label={`Reserve ${item.name}`} onClick={() => void act('/reservations', `${item.name} reserved. Pick it up at the lending desk.`, { equipmentId: item.id })}>{item.available ? 'Reserve' : 'Unavailable'}</button> : !user && item.available ? <button className="secondary" disabled={checking || busy} onClick={() => emailInput.current?.focus()}>Sign in to reserve</button> : user?.role === 'Staff' ? <span className="muted">Student borrowing</span> : null}
              </div>
            </article>)}</div>}
        </> : <>
          <div className="filters reservation-filters"><div><h2>{user?.role === 'Staff' ? 'Manage lending' : 'Your reservations'}</h2><p>Current loans and past activity, all in one place.</p></div>
            <label>Status<select value={status} onChange={e => { setStatus(e.target.value); setReservationPage(1); }}><option value="">All statuses</option>{Object.entries(statuses).map(([key, label]) => <option key={key} value={key}>{label}</option>)}</select></label>
          </div>
          {user?.role === 'Staff' && <div className="filters">
            <label className="search">Search lending<input type="search" placeholder="Student name, equipment or asset code…" value={lendingSearch} onChange={e => { setLendingSearch(e.target.value); setReservationPage(1); }}/></label>
            <span role="status">{loading ? 'Loading…' : `${filteredReservations.length} matching reservations`}</span>
          </div>}
          {loading ? <p className="empty" role="status">Loading reservations…</p> : filteredReservations.length === 0 ? <div className="empty"><h3>{loadError ? 'Reservations could not be loaded' : lendingTerm && user?.role === 'Staff' ? 'No matching reservations' : 'No reservations here yet'}</h3><p>{loadError ? 'Use Refresh to try again.' : lendingTerm && user?.role === 'Staff' ? 'Try another student, equipment name or asset code, or clear the search. Check the status filter too.' : status ? 'Choose another status to see more activity.' : 'Reserve an available item from the equipment catalog.'}</p></div> :
            <div className="reservation-list">{filteredReservations.slice(start, start + pageSize).map(record => <article className="reservation-card" key={record.id}>
              <div className="reservation-main"><div className="item-content"><p className="item-meta">#{record.id} / {record.assetCode}</p><h3>{record.equipmentName}</h3><p className="description">{user?.role === 'Staff' ? `${record.studentName} · ` : ''}{dateTime(record.createdUtc)}</p>
                {record.status === 'Reserved' && <p className="description">Collect before {dateTime(record.pickupDeadlineUtc)}. Uncollected reservations expire automatically.</p>}
                {record.history.some(event => event.eventType === 'Expired') && <p className="description">Expired: not collected within 3 days. Equipment released.</p>}
              </div>
                <div className="item-actions"><span className={`badge ${record.status === 'Reserved' || record.status === 'CheckedOut' ? 'active' : 'unavailable'}`}>{statuses[record.status]}</span>
                  {user?.role === 'Student' && record.status === 'Reserved' && <button className="secondary" disabled={disabled} aria-label={`Cancel reservation ${record.id}`} onClick={() => void act(`/reservations/${record.id}/cancel`, `Reservation #${record.id} cancelled.`)}>Cancel reservation</button>}
                  {user?.role === 'Staff' && record.status === 'Reserved' && <button disabled={disabled} aria-label={`Record pickup for reservation ${record.id}`} onClick={() => void act(`/staff/reservations/${record.id}/pickup`, `Pickup recorded for #${record.id}.`)}>Record pickup</button>}
                  {user?.role === 'Staff' && record.status === 'CheckedOut' && <button disabled={disabled} aria-label={`Record return for reservation ${record.id}`} onClick={() => void act(`/staff/reservations/${record.id}/return`, `Return recorded for #${record.id}.`)}>Record return</button>}
                </div>
              </div>
              <details><summary>History <span>({record.history.length} events)</span></summary><ol className="history">{record.history.map(event => <li key={event.id}><strong>{event.eventType}</strong><span>{event.actorName} · {dateTime(event.occurredUtc)}</span></li>)}</ol></details>
            </article>)}</div>}
        </>}
        {!loading && <Pagination total={total} page={page} size={pageSize} onPage={isCatalog ? setCatalogPage : setReservationPage} onSize={size => { setPageSize(size); setCatalogPage(1); setReservationPage(1); }}/>}
      </section>
      <footer><span>CELD · Campus Equipment Lending Desk</span><span>Up to 3 active reservations per student, including checked-out items. Collect within 3 days (72 hours).</span></footer>
    </main>
  </div>;
}
