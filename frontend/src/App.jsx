import { useEffect, useState } from 'react';
import { Link, NavLink, Navigate, Route, Routes, useNavigate } from 'react-router-dom';
import { authApi } from './api';
import { ContentPage } from './ContentPage';
import { AboutPage, ContactPage, PageHeader } from './PortfolioPages';

export function App() {
  const [session, setSession] = useState({ loading: true, user: null, error: '' });
  const [logoutPending, setLogoutPending] = useState(false);

  useEffect(() => {
    const controller = new AbortController();
    authApi.current(controller.signal).then(
      user => setSession({ loading: false, user, error: '' }),
      error => {
        if (!controller.signal.aborted) setSession({ loading: false, user: null, error: error.message });
      },
    );
    return () => controller.abort();
  }, []);

  const canEdit = session.user?.roles.some(role => role === 'Editor' || role === 'Admin');
  async function logout() {
    setLogoutPending(true);
    try {
      await authApi.logout();
      setSession({ loading: false, user: null, error: '' });
    } catch (error) {
      setSession(current => ({ ...current, error: error.message }));
    } finally {
      setLogoutPending(false);
    }
  }

  return <>
    <a className="skip-link" href="#main">Ga naar inhoud</a>
    <nav className="site-nav" aria-label="Hoofdnavigatie">
      <div className="container">
        <Link className="logo" to="/">Sergio Mendez</Link>
        <ul>
          <li><NavLink to="/" end>Wie ben ik</NavLink></li>
          <li><NavLink to="/projects">Projecten</NavLink></li>
          <li><NavLink to="/blogposts">Blog</NavLink></li>
          <li><NavLink to="/contact">Contact</NavLink></li>
        </ul>
        <div className="account">
          {session.loading ? <span role="status">Sessie laden…</span> : session.user ?
            <><span>{session.user.email} · {session.user.roles.join(', ')}</span>
              <button type="button" className="secondary" disabled={logoutPending} onClick={logout}>Uitloggen</button></> :
            <><NavLink to="/login">Inloggen</NavLink><NavLink to="/register">Registreren</NavLink></>}
        </div>
      </div>
    </nav>
    <main className="main" id="main">
      {session.error && <div className="wrap"><p className="message error" role="alert">{session.error}</p></div>}
      <Routes>
        <Route path="/" element={<AboutPage />} />
        <Route path="/contact" element={<ContactPage />} />
        {['projects', 'blogposts'].map(resource => [
          <Route key={resource} path={'/' + resource} element={<ContentPage resource={resource} canEdit={canEdit} />} />,
          <Route key={resource + '-detail'} path={'/' + resource + '/:id'} element={<ContentPage resource={resource} canEdit={canEdit} />} />,
        ])}
        <Route path="/login" element={session.user ? <Navigate to="/projects" replace /> :
          <AuthForm key="login" mode="login" onLogin={user => setSession({ loading: false, user, error: '' })} />} />
        <Route path="/register" element={session.user ? <Navigate to="/projects" replace /> :
          <AuthForm key="register" mode="register" />} />
        <Route path="*" element={<><PageHeader title="Pagina niet gevonden" /><div className="wrap"><Link to="/projects">Naar projecten</Link></div></>} />
      </Routes>
    </main>
    <footer><p>© 2026 Sergio Mendez · Portfolio op Azure</p></footer>
  </>;
}

function AuthForm({ mode, onLogin }) {
  const navigate = useNavigate();
  const register = mode === 'register';
  const [state, setState] = useState({ pending: false, error: '', result: '' });

  async function submit(event) {
    event.preventDefault();
    const body = Object.fromEntries(new FormData(event.currentTarget));
    setState({ pending: true, error: '', result: '' });
    try {
      if (register) {
        const response = await authApi.register(body);
        setState({ pending: false, error: '', result: response.bericht });
      } else {
        await authApi.login(body);
        const user = await authApi.current();
        if (!user) throw new Error('De browser heeft de aanmeldcookie niet kunnen gebruiken.');
        onLogin(user);
        navigate('/projects', { replace: true });
      }
    } catch (error) {
      setState({ pending: false, error: error.status === 401 ? 'E-mailadres of wachtwoord is onjuist.' : error.message, result: '' });
    }
  }

  return <>
    <PageHeader title={register ? 'Registreren' : 'Inloggen'} />
    <div className="wrap">
    {state.result ? <><p className="message" role="status">{state.result}</p><Link to="/login">Naar inloggen</Link></> :
      <form className="panel auth-form" onSubmit={submit}>
        <label>E-mailadres<input type="email" name="email" autoComplete="email" required /></label>
        <label>Wachtwoord<input type="password" name="wachtwoord" autoComplete={register ? 'new-password' : 'current-password'} required /></label>
        {state.error && <p className="message error" role="alert">{state.error}</p>}
        <button disabled={state.pending}>{state.pending ? 'Bezig…' : register ? 'Account maken' : 'Inloggen'}</button>
      </form>}
    </div>
  </>;
}
