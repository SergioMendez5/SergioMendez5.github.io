import { useEffect, useRef, useState } from 'react';
import { Link, useLocation, useNavigate, useParams } from 'react-router-dom';
import { contentApi } from './api';
import { PageHeader } from './PortfolioPages';

const collections = {
  projects: {
    title: 'Projecten', noun: 'project', description: 'Een overzicht van wat ik bouw en waar ik aan werk.',
    fields: [['titel', 'Titel'], ['beschrijving', 'Beschrijving', 'textarea'], ['categorie', 'Categorie'],
      ['gitHubUrl', 'GitHub-URL', 'url'], ['datum', 'Datum', 'date']],
  },
  blogposts: {
    title: 'Blog', noun: 'blogpost', description: 'Notities over wat ik leer en hoe ik het toepas.',
    fields: [['titel', 'Titel'], ['inhoud', 'Inhoud', 'textarea'], ['publicatiedatum', 'Publicatiedatum', 'date']],
  },
};
const dateFormat = new Intl.DateTimeFormat('nl-NL', { dateStyle: 'medium', timeZone: 'UTC' });

export function ContentPage({ resource, canEdit }) {
  const { id } = useParams();
  return <ContentView key={resource + '/' + (id ?? '')} resource={resource} id={id} canEdit={canEdit} />;
}

function ContentView({ resource, id, canEdit }) {
  const collection = collections[resource];
  const navigate = useNavigate();
  const [data, setData] = useState(null);
  const [loadError, setLoadError] = useState('');
  const [attempt, setAttempt] = useState(0);
  const [editing, setEditing] = useState(false);
  const location = useLocation();
  const [notice, setNotice] = useState(location.state?.notice ?? '');
  const [actionError, setActionError] = useState('');
  const [pending, setPending] = useState(false);
  const confirmation = useRef(null);

  useEffect(() => {
    const controller = new AbortController();
    contentApi.read(resource, id, controller.signal).then(
      result => { if (!controller.signal.aborted) setData(result); },
      error => { if (!controller.signal.aborted) setLoadError(error.message); },
    );
    return () => controller.abort();
  }, [resource, id, attempt]);

  async function save(values) {
    setActionError('');
    setNotice('');
    setPending(true);
    try {
      const result = await contentApi.save(resource, id, values);
      setData(current => id ? result : [...(current ?? []), result]);
      setNotice(id ? 'Wijzigingen opgeslagen.' : 'Item toegevoegd.');
      setEditing(false);
    } catch (error) {
      setActionError(error.message);
    } finally {
      setPending(false);
    }
  }

  async function remove() {
    setActionError('');
    setNotice('');
    setPending(true);
    try {
      await contentApi.remove(resource, id);
      navigate('/' + resource, { replace: true, state: { notice: 'Item verwijderd.' } });
    } catch (error) {
      setActionError(error.message);
    } finally {
      setPending(false);
    }
  }

  const title = id ? data?.titel ?? collection.title : collection.title;
  return <>
    <PageHeader title={title} description={id ? undefined : collection.description} />
    <div className="wrap">
    {id && <Link className="back" to={'/' + resource}>← {collection.title}</Link>}
    <div className="page-heading">
      {!id && <h2>{resource === "projects" ? "Alle projecten" : "Alle blogposts"}</h2>}
      {canEdit && data && <div className="actions">
        <button type="button" disabled={pending} onClick={() => { setEditing(!editing); setActionError(''); }}>
          {editing ? 'Formulier sluiten' : id ? 'Wijzigen' : 'Nieuw ' + collection.noun}
        </button>
        {id && <button className="secondary danger" type="button" disabled={pending} onClick={() => confirmation.current.showModal()}>Verwijderen</button>}
      </div>}
    </div>
    {notice && <p className="message" role="status">{notice}</p>}
    {actionError && <p className="message error" role="alert">{actionError}</p>}
    {editing && canEdit && <ItemForm collection={collection} item={id ? data : null} onSave={save} pending={pending} />}
    {loadError ? <div className="panel"><p role="alert">{loadError}</p>
      <button className="secondary" onClick={() => { setLoadError(''); setAttempt(attempt + 1); }}>Opnieuw proberen</button></div> :
      data === null ? <p role="status">Gegevens laden…</p> :
      id ? <Detail item={data} /> : <ItemList items={data} resource={resource} collection={collection} />}
    <dialog ref={confirmation} aria-labelledby="delete-title">
      <h2 id="delete-title">Item verwijderen?</h2>
      <p>Wil je “{data?.titel}” definitief verwijderen?</p>
      <form method="dialog" className="actions">
        <button className="secondary" autoFocus>Annuleren</button>
        <button className="danger" onClick={remove}>Verwijderen</button>
      </form>
    </dialog>
    </div>
  </>;
}

function ItemList({ items, resource, collection }) {
  return items.length === 0 ? <p className="panel" role="status">Er zijn nog geen {resource === 'projects' ? 'projecten' : 'blogposts'}.</p> :
    <ul className="blokken">{items.map(item => <li className="blok" key={item.id}>
      <p className="label">{item.categorie ?? dateFormat.format(new Date(item.publicatiedatum))}</p>
      <h3><Link to={'/' + resource + '/' + item.id}>{item.titel}</Link></h3>
      <p>{(item.beschrijving ?? item.inhoud).slice(0, 170)}</p>
    </li>)}</ul>;
}

function Detail({ item }) {
  const url = /^https?:\/\//i.test(item.gitHubUrl ?? '') ? item.gitHubUrl : null;
  return <article className="blok detail">
    <p className="meta">{[item.categorie, dateFormat.format(new Date(item.datum ?? item.publicatiedatum))].filter(Boolean).join(' · ')}</p>
    <p className="body-copy">{item.beschrijving ?? item.inhoud}</p>
    {url && <a href={url}>Bekijk op GitHub</a>}
  </article>;
}

function ItemForm({ collection, item, onSave, pending }) {
  function submit(event) {
    event.preventDefault();
    const values = Object.fromEntries(new FormData(event.currentTarget));
    for (const [field, , type] of collection.fields) {
      if (type === 'date') values[field] += 'T00:00:00Z';
    }
    onSave(values);
  }
  return <form className="panel item-form" onSubmit={submit}>
    <h3>{item ? 'Wijzig ' + collection.noun : 'Nieuw ' + collection.noun}</h3>
    {collection.fields.map(([field, label, type]) => <label key={field}>{label}
      {type === 'textarea' ? <textarea name={field} rows="5" defaultValue={item?.[field] ?? ''} required /> :
        <input name={field} type={type ?? 'text'} defaultValue={type === 'date' ? (item?.[field] ?? '').slice(0, 10) : item?.[field] ?? ''} required={field !== 'gitHubUrl'} />}
    </label>)}
    <button disabled={pending}>{pending ? 'Opslaan…' : 'Opslaan'}</button>
  </form>;
}
