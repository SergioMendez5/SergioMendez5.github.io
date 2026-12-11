import { useEffect, useState } from 'react';
import { Link, NavLink, Navigate, Route, Routes, useNavigate } from 'react-router-dom';
import { authApi } from './api';
import { ContentPage } from './ContentPage';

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
    <a className="skip" href="#main">Naar inhoud</a>
    <header className="site-header">
      <div className="wrap header-inner">
        <Link className="brand" to="/projects">Sergio Mendez<span>.</span></Link>
        <nav aria-label="Hoofdnavigatie">
          <NavLink to="/projects">Projecten</NavLink>
          <NavLink to="/blogposts">Blog</NavLink>
        </nav>
        <div className="account">
          {session.loading ? <span role="status">Sessie laden…</span> : session.user ?
            <><span>{session.user.email} · {session.user.roles.join(', ')}</span>
              <button type="button" className="secondary" disabled={logoutPending} onClick={logout}>Uitloggen</button></> :
            <><NavLink to="/login">Inloggen</NavLink><NavLink to="/register">Registreren</NavLink></>}
        </div>
      </div>
    </header>
    <main className="wrap main" id="main">
      {session.error && <p className="message error" role="alert">{session.error}</p>}
      <Routes>
        <Route path="/" element={<Navigate to="/projects" replace />} />
        {['projects', 'blogposts'].map(resource => [
          <Route key={resource} path={'/' + resource} element={<ContentPage resource={resource} canEdit={canEdit} />} />,
          <Route key={resource + '-detail'} path={'/' + resource + '/:id'} element={<ContentPage resource={resource} canEdit={canEdit} />} />,
        ])}
        <Route path="/login" element={session.user ? <Navigate to="/projects" replace /> :
          <AuthForm key="login" mode="login" onLogin={user => setSession({ loading: false, user, error: '' })} />} />
        <Route path="/register" element={session.user ? <Navigate to="/projects" replace /> :
          <AuthForm key="register" mode="register" />} />
        <Route path="*" element={<><h1>Pagina niet gevonden</h1><Link to="/projects">Naar projecten</Link></>} />
      </Routes>
    </main>
    <footer className="wrap footer">Portfolio van Sergio Mendez</footer>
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

  return <section className="auth">
    <h1>{register ? 'Registreren' : 'Inloggen'}</h1>
    {state.result ? <><p className="message" role="status">{state.result}</p><Link to="/login">Naar inloggen</Link></> :
      <form className="panel" onSubmit={submit}>
        <label>E-mailadres<input type="email" name="email" autoComplete="email" required /></label>
        <label>Wachtwoord<input type="password" name="wachtwoord" autoComplete={register ? 'new-password' : 'current-password'} required /></label>
        {state.error && <p className="message error" role="alert">{state.error}</p>}
        <button disabled={state.pending}>{state.pending ? 'Bezig…' : register ? 'Account maken' : 'Inloggen'}</button>
      </form>}
  </section>;
}
