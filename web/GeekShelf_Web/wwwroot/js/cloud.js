import { auth } from "./firebase-config.js";

// Website type -> Android type and shelf. Wishlist, Collectible and Book stay in this browser.
const map = {
  Game: ['GAME', 'SHELF_TOP_ROOM1'], Comic: ['COMIC_BOOK', 'SHELF_RIGHT_FACING'],
  Movie: ['MOVIE', 'SHELF_RIGHT_ROOM2'], 'TV Show': ['TV_SERIES', 'SHELF_RIGHT_ROOM2'],
  Anime: ['ANIME', 'SHELF_TOP_LEFT_ROOM2'], Manga: ['MANGA', 'SHELF_TOP_RIGHT_ROOM2']
};
const artKey = 'gs-web-art';
function readArt() { try { return JSON.parse(localStorage.getItem(artKey)) || {}; } catch { return {}; } }

async function call(method, id, body) {
  const response = await fetch('/api/collection' + (id ? '/' + encodeURIComponent(id) : ''), {
    method,
    headers: { Authorization: 'Bearer ' + await auth.currentUser.getIdToken(), 'Content-Type': 'application/json' },
    body: body && JSON.stringify(body)
  });
  if (!response.ok) throw new Error(`Could not sync your collection (error ${response.status}).`);
  return response.status === 204 ? null : response.json();
}

function toWeb(data) {
  const type = Object.keys(map).find(k => map[k][0] === data.mediaType);
  const art = readArt()[data.id] || {};
  return type && { ...data, type, cloud: true, description: data.comments || '',
    cover: art.cover || (data.imageUrl || '').replace(/^(http:)?\/\//, 'https://'),
    backdrop: art.backdrop || data.backdropUrl || art.cover || data.imageUrl || '' };
}

window.gsCloud = {
  async details(type, id) {
    if (!map[type]) return {};
    const response = await fetch(`/api/search?type=${map[type][0]}&q=x&id=${encodeURIComponent(id)}`,
      { headers: { Authorization: 'Bearer ' + await auth.currentUser.getIdToken() } });
    return response.ok ? response.json() : {};
  },
  async search(type, query) {
    if (!map[type]) throw new Error('Search is not available for this type.');
    const response = await fetch(`/api/search?type=${map[type][0]}&q=${encodeURIComponent(query)}`,
      { headers: { Authorization: 'Bearer ' + await auth.currentUser.getIdToken() } });
    const data = await response.json().catch(() => null);
    if (!response.ok) throw new Error(data?.detail || `Search failed (error ${response.status}).`);
    return data;
  },

  list: async () => (await call('GET')).map(toWeb).filter(Boolean),

  async remove(item) { if (item.cloud) await call('DELETE', item.id); },

  async save(item, original) {
    const target = map[item.type];
    if (!target) {
      await this.remove(original || {});
      return { ...item, cloud: false };
    }
    const existing = original?.cloud ? original : null;
    const moved = !existing || existing.type !== item.type;
    const data = await call(existing ? 'PUT' : 'POST', existing?.id, {
      mediaType: target[0], title: item.title, externalId: item.externalId || '',
      imageUrl: item.imageUrl || '', rating: item.rating, comments: item.description,
      shelfId: moved ? target[1] : null, shelfPosition: existing?.shelfPosition || 0,
      status: item.status, genres: item.genres, progress: item.progress,
      backdropUrl: /^https:/.test(item.backdrop) && item.backdrop !== item.cover && item.backdrop !== item.imageUrl ? item.backdrop : null
    });
    // Uploaded artwork is too large for Firestore, so it stays in this browser
    const art = readArt();
    art[data.id] = { cover: item.cover?.startsWith('data:') ? item.cover : '', backdrop: item.backdrop || '' };
    try { localStorage.setItem(artKey, JSON.stringify(art)); } catch { console.warn('Artwork was not saved'); }
    return toWeb(data);
  }
};
