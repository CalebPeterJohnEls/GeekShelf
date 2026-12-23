import "./cloud.js";
import "./import.js";
import { auth, db } from "./firebase-config.js";
import { onAuthStateChanged, signOut } from "https://www.gstatic.com/firebasejs/12.0.0/firebase-auth.js";
import { ref, get } from "https://www.gstatic.com/firebasejs/12.0.0/firebase-database.js";

const loginUrl = document.querySelector('#logout').href;

onAuthStateChanged(auth, async user => {
  if (!user) return location.replace(loginUrl);
  window.gsCloud.list()
    .then(items => window.dispatchEvent(new CustomEvent('gs-items', { detail: items })))
    .catch(e => window.dispatchEvent(new CustomEvent('gs-items-error', { detail: e.message })));
  let data = {};
  try { data = (await get(ref(db, `users/${user.uid}`))).val() || {}; }
  catch (e) { console.error('Profile load failed', e); }
  // Android may store the avatar with line breaks and without a data: prefix
  let avatar = (data.avatarBase64 || '').replace(/\s/g, '');
  if (avatar && !avatar.startsWith('data:')) avatar = 'data:image/jpeg;base64,' + avatar;
  window.dispatchEvent(new CustomEvent('gs-user', { detail: { name: data.username || user.displayName || 'Collector', avatar } }));
});

document.querySelectorAll('#logout, #profile-logout').forEach(link => link.addEventListener('click', async e => {
  e.preventDefault();
  await signOut(auth);
  location.href = loginUrl;
}));
