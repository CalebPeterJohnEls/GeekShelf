# GeekShelf 🥸

**A unified collection tracker for gamers and readers, on Android and the web.**

<img width="250" height="250" alt="GeekShelfLogo" src="https://github.com/user-attachments/assets/29e51512-f600-4a8c-b5c5-1f2424ab2475" />

GeekShelf gives you a single place to track games, comics, manga, anime, movies and TV shows, instead of juggling several single-purpose trackers.

[Figma design](https://www.figma.com/design/j6FQxlp1NqA51QnuGRX3YE/Untitled?node-id=0-1&t=kJS8aHzMYUk720lZ-1)

---

## 📝 About this version

GeekShelf began as a college group project for PROG7314: a mobile-first Android app. I (Caleb) decided to keep improving it and to give it a website as well. The website signs in with the same Firebase account as the app and shows the same collection.

## 📚 Contents

- [Website features](#-website-features)
- [Architecture](#-architecture)
- [Running the website](#-running-the-website)
- [Original plan](#-original-plan)
- [Team](#-team)

## ✨ Website features

| Feature | Description |
|---|---|
| **Shared account** | Email and Google sign-in, using the same collection as the Android app |
| **Pixel room** | A shelf or cabinet for each media type |
| **Retro PC search** | Search by media type, with cover art, in a CRT-style terminal |
| **Account linking** | Import Steam, PlayStation and Xbox libraries, and unlink them again |
| **Steam wishlist** | Imports titles with prices and discounts |
| **Filtering and profile** | Filter games by platform, and edit your username and picture |

**Current limitations**
- The website runs locally and is not deployed yet.
- PlayStation and Xbox wishlists and Epic Games linking are not supported.
- The web wishlist is stored in the browser and does not sync to the app.

## 🤖 Architecture

```mermaid
flowchart TD
    A["Android app<br/>Kotlin, Jetpack Compose"] --> F["Firebase<br/>Auth, Firestore, Realtime Database"]
    W["Website<br/>ASP.NET Core MVC"] -- sign-in and profile --> F
    W -- collection, search, imports --> B["GeekShelf API<br/>ASP.NET Core Web API"]
    B -- user's Firebase token --> F
    B --> E["Steam, PSN, OpenXBL<br/>TheGamesDB, OMDb, Google Books,<br/>Comic Vine, AniList"]
```

The API verifies each user's Firebase token and keeps the service keys off the browser.

| Folder | Contents |
|---|---|
| `android` | Android app |
| `web/GeekShelf_Web` | Website |
| `backend/GeekShelf_API` | Web API |

## 🚀 Running the website

You need the .NET 10 SDK and access to the Firebase project. To use your own, change the config in `wwwroot/js/firebase-config.js` and the project ID in the API's `Program.cs`.

Set keys for the services you want:

```powershell
cd backend/GeekShelf_API
dotnet user-secrets set "STEAM_API_KEY" "your-key"
```

| Secret | Used for |
|---|---|
| `STEAM_API_KEY` | Steam library |
| `PSN_NPSSO` | PlayStation import (expires every couple of months) |
| `OPENXBL_API_KEY` | Xbox import |
| `THEGAMESDB_API_KEY` | Game search |
| `OMDB_API_KEY` | Movie and TV search |
| `GOOGLE_BOOKS_API_KEY` | Comic search |
| `COMICVINE_API_KEY` | Optional, more accurate comic search |

Then run each of these from the repository root, in its own terminal:

```powershell
dotnet run --project backend/GeekShelf_API
dotnet run --project web/GeekShelf_Web
```

Open the address the website prints. Never commit API keys or tokens.

## 🎯 Original plan

The group planned these for the app. This list records the goals and does not mean each one is finished:

- Linking Steam, PlayStation, Xbox, Epic and Crunchyroll accounts
- Shelf view with lists, tags and priorities
- Offline-first use with background sync
- Push notifications and wishlist price alerts
- Multi-language support, including South African languages
- SSO and biometric sign-in
- Badges, streaks and statistics
- Personalised recommendations

## 🫱🏻‍🫲🏾 Team

Original PROG7314 group (BCAD0701):

- Caleb Peter-John Els
- Joshua Kyle Meyer
- Olwethu Ruselo

The website and updates in this version are being developed by Caleb.