import { auth, db } from "./firebase-config.js";
import { signInWithEmailAndPassword, createUserWithEmailAndPassword, signInWithPopup, GoogleAuthProvider, sendPasswordResetEmail }
  from "https://www.gstatic.com/firebasejs/12.0.0/firebase-auth.js";
import { ref, get, set } from "https://www.gstatic.com/firebasejs/12.0.0/firebase-database.js";

const $ = s => document.querySelector(s);
const root = $('.auth'), login = $('#login-form'), register = $('#register-form');
const say = text => $('#notice').textContent = text;
const messages = {
  'auth/invalid-credential': 'Incorrect email or password.',
  'auth/email-already-in-use': 'That email already has an account.',
  'auth/weak-password': 'Use at least 6 characters for your password.',
  'auth/invalid-email': 'Enter a valid email address.',
  'auth/popup-closed-by-user': 'Google sign-in was cancelled.',
  'auth/unauthorized-domain': 'This domain is not authorised in Firebase.'
};

let busy = false;
async function run(action) {
  if (busy) return;
  busy = true; say('Please wait…');
  try { await action(); }
  catch (e) { console.error(e); say(messages[e.code] || 'Something went wrong. Please try again.'); }
  finally { busy = false; }
}
const enter = () => location.href = root.dataset.home;

login.addEventListener('submit', e => {
  e.preventDefault();
  run(async () => {
    await signInWithEmailAndPassword(auth, login.querySelector('[type=email]').value.trim(), login.querySelector('.password input').value);
    enter();
  });
});

register.addEventListener('submit', e => {
  e.preventDefault();
  const { username, password, confirm } = register.elements;
  if (password.value !== confirm.value) return say('Passwords do not match.');
  run(async () => {
    const { user } = await createUserWithEmailAndPassword(auth, register.querySelector('[type=email]').value.trim(), password.value);
    await set(ref(db, `users/${user.uid}/username`), username.value.trim());
    enter();
  });
});

document.querySelectorAll('[data-google]').forEach(button => button.onclick = () => run(async () => {
  const { user } = await signInWithPopup(auth, new GoogleAuthProvider());
  const name = ref(db, `users/${user.uid}/username`);
  if (!(await get(name)).exists()) await set(name, user.displayName || 'Collector');
  enter();
}));

$('#forgot').onclick = () => {
  const email = login.querySelector('[type=email]').value.trim();
  if (!email) return say('Enter your email first.');
  run(async () => {
    await sendPasswordResetEmail(auth, email);
    say('If that account exists, a reset email is on its way.');
  });
};
