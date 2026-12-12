export class ApiError extends Error {
  constructor(status, data) {
    const validation = Object.values(data?.errors ?? {}).flat();
    const message = {
      401: 'Je aanmelding is verlopen. Log in en probeer het opnieuw.',
      403: 'Je hebt hier de rol Editor of Admin voor nodig.',
      404: 'Dit item bestaat niet.',
    }[status] ?? (validation.join(' ') || data?.bericht || 'De API kon het verzoek niet verwerken.');
    super(message);
    this.status = status;
  }
}

async function request(path, { method = 'GET', body, signal } = {}) {
  const headers = {};
  if (body !== undefined) headers['Content-Type'] = 'application/json';
  if (method !== 'GET') {
    const { requestToken } = await request('/auth/csrf', { signal });
    headers['X-CSRF-TOKEN'] = requestToken;
  }

  let response;
  try {
    response = await fetch('/api' + path, {
      method, signal, credentials: 'same-origin',
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
    });
  } catch (error) {
    if (error.name === 'AbortError') throw error;
    throw new Error('De API is niet bereikbaar. Probeer het later opnieuw.');
  }
  if (response.status === 204) return null;
  const data = await response.json().catch(() => null);
  if (!response.ok) throw new ApiError(response.status, data);
  if (data === null) throw new Error('De API gaf geen geldig antwoord.');
  return data;
}

export const authApi = {
  async current(signal) {
    try {
      return await request('/auth/me', { signal });
    } catch (error) {
      if (error.status === 401) return null;
      throw error;
    }
  },
  register: body => request('/auth/register', { method: 'POST', body }),
  login: body => request('/auth/login', { method: 'POST', body }),
  logout: () => request('/auth/logout', { method: 'POST' }),
};

export const contentApi = {
  read: (resource, id, signal) => request('/' + resource + (id ? '/' + encodeURIComponent(id) : ''), { signal }),
  save: (resource, id, body) => request('/' + resource + (id ? '/' + encodeURIComponent(id) : ''), {
    method: id ? 'PUT' : 'POST', body,
  }),
  remove: (resource, id) => request('/' + resource + '/' + encodeURIComponent(id), { method: 'DELETE' }),
};
