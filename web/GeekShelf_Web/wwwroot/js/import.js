import { auth } from "./firebase-config.js";

// Binds the Steam and PSN forms in Settings > Linked Accounts
document.querySelectorAll('form[data-import]').forEach(form => {
  const platform = form.dataset.import;
  const input = form.querySelector('input'), button = form.querySelector('button'), status = form.querySelector('[role=status]');
  const key = () => `gs-import-${platform}-${auth.currentUser?.uid}`;

  // Fill in the last account used by this GeekShelf user on this browser
  auth.authStateReady().then(() => { input.value = localStorage.getItem(key()) || ''; });

  form.querySelector('[data-unlink]').addEventListener('click', async e => {
    const name = { psn: 'PlayStation', xbox: 'Xbox', steam: 'Steam' }[platform];
    if (!confirm(`Unlink ${name}? This deletes all ${name} games from your shelf, on your phone too, including their ratings and notes.`)) return;
    e.target.disabled = true;
    status.textContent = 'Unlinking…';
    try {
      const response = await fetch('/api/import/' + platform, {
        method: 'DELETE', headers: { Authorization: 'Bearer ' + await auth.currentUser.getIdToken() }
      });
      const data = await response.json().catch(() => null);
      if (!response.ok) throw new Error(data?.detail || `Unlink failed (error ${response.status}).`);
      if (platform === 'steam') window.dispatchEvent(new CustomEvent('gs-wishlist', { detail: { remove: true } }));
      localStorage.removeItem(key());
      input.value = '';
      status.textContent = `Removed ${data.removed} games.`;
      window.dispatchEvent(new CustomEvent('gs-items', { detail: await window.gsCloud.list() }));
    } catch (err) { status.textContent = err.message; }
    finally { e.target.disabled = false; }
  });

  form.querySelector('[data-wishlist]')?.addEventListener('click', async e => {
    const account = input.value.trim();
    if (!account) { status.textContent = 'Enter your Steam profile link first.'; return; }
    e.target.disabled = true;
    status.textContent = 'Importing wishlist…';
    try {
      const response = await fetch('/api/import/steam-wishlist', {
        method: 'POST',
        headers: { Authorization: 'Bearer ' + await auth.currentUser.getIdToken(), 'Content-Type': 'application/json' },
        body: JSON.stringify({ account })
      });
      const data = await response.json().catch(() => null);
      if (!response.ok) throw new Error(data?.detail || `Wishlist import failed (error ${response.status}).`);
      localStorage.setItem(key(), account);
      const detail = { add: data };
      window.dispatchEvent(new CustomEvent('gs-wishlist', { detail }));
      status.textContent = `Added ${detail.added} wishlist games.`;
    } catch (err) { status.textContent = err.message; }
    finally { e.target.disabled = false; }
  });

  form.addEventListener('submit', async e => {
    e.preventDefault();
    const account = input.value.trim();
    if (!account) return;
    button.disabled = true;
    status.textContent = 'Importing… large libraries can take a minute.';
    try {
      const response = await fetch('/api/import/' + platform, {
        method: 'POST',
        headers: { Authorization: 'Bearer ' + await auth.currentUser.getIdToken(), 'Content-Type': 'application/json' },
        body: JSON.stringify({ account })
      });
      const data = await response.json().catch(() => null);
      if (!response.ok) throw new Error(data?.detail || `Import failed (error ${response.status}).`);
      localStorage.setItem(key(), account);
      status.textContent = `Added ${data.added} games and refreshed ${data.updated}.`;
      window.dispatchEvent(new CustomEvent('gs-items', { detail: await window.gsCloud.list() }));
    } catch (err) { status.textContent = err.message; }
    finally { button.disabled = false; }
  });
});
