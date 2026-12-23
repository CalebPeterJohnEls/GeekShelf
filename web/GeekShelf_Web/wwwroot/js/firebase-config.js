import { initializeApp } from "https://www.gstatic.com/firebasejs/12.0.0/firebase-app.js";
import { getAuth } from "https://www.gstatic.com/firebasejs/12.0.0/firebase-auth.js";
import { getDatabase } from "https://www.gstatic.com/firebasejs/12.0.0/firebase-database.js";

// Web config is safe to ship to the browser. Access is controlled by security rules.
const app = initializeApp({
  apiKey: "AIzaSyDYlBno9sHFKvAVeT3kksdhoUHQOpE8HhU",
  authDomain: "geekshelfonline.firebaseapp.com",
  databaseURL: "https://geekshelfonline-default-rtdb.firebaseio.com",
  projectId: "geekshelfonline",
  storageBucket: "geekshelfonline.firebasestorage.app",
  messagingSenderId: "434598467238",
  appId: "1:434598467238:web:acf6d72a26ec162d2cc667"
});

export const auth = getAuth(app);
export const db = getDatabase(app);
