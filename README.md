# GeekShelf
A cross-platform entertainment management platform for games, anime, manga, comics, movies and TV series. Originally developed as an academic group project, GeekShelf is being independently expanded into a connected Android and web application.

## Local UI preview
Merge this update into the existing GeekShelf repository (keep android and .git). Run `powershell -ExecutionPolicy Bypass -File .\SetupPreview.ps1` from the repository root with .NET 10 SDK installed. Open http://localhost:5147. The font is bundled. Alternatively, run `docker compose up --build` and open http://localhost:8083. The API is optional for the UI preview. Use fictional details or Enter demo room; no authentication, credentials transmission, or Firebase connection is implemented. Do not deploy as production authentication. Theme colors are local approximations; themed posters and collectibles are not implemented.

## Collection preview (0.2.0)
The supplied Jersey 10 font is bundled, so the Android project is not required to launch the preview. Use SetupPreview.ps1, Visual Studio, or Docker as before. Click a room cabinet or My Collections to open its corresponding four-row collection. The computer opens the add-item dialog. Use Add Item, click an existing cover to view details, then Edit Item or Delete Item (with confirmation). Choose a type to move an item to its matching collection. Use optional local image files for cover art and backdrop. Images are resized in the browser. The fictional starter titles use stylised title covers, not external media artwork. All items and themes persist only in localStorage on the current browser and origin; they are shared across preview users on that browser. No credentials, uploads, API calls or Firebase are needed for collection operations. Clearing site data restores the starter collection. Browser storage limits apply.

The UI preview remains unauthenticated and must not be deployed as a production account system. The API foundation is unchanged and optional for this local preview. Theme decorations remain placeholders. In the new ZIP, merge the web/backend files and root files into your existing repository without removing android or .git; review existing README and changelog before replacing.

### Verification
JavaScript syntax and collection state transitions (create, rating, save, edit/move, delete/cancel) were checked with a mocked DOM, and project/asset paths were checked statically. The editing environment lacks a .NET SDK and a working Chromium binary, so the full ASP.NET build and rendering, image-picker flow, and real browser interaction still need to be verified locally.

## App-style website preview (0.3.0)
- Use the header hamburger or sidebar arrow to collapse/reopen navigation. On small screens the navigation slides over the room and closes on selection or Escape.
- Home displays both original Android room sections side by side on desktop, with a Room 1 / Room 2 switch on smaller screens. The five cabinets map to Games, Comics, Anime, Manga and Movies & TV. Use the Collections button for the additional legacy Collectibles category.
- Wishlist has its own navigation tab and a white pixel-card list. Add items there, view details and edit or delete them. To move a wishlist entry into a collection, edit its Type. No live Steam prices or account linking.
- Profile follows the original app's avatar, username, edit and logout layout. Change the local username/avatar, or restore the original default avatar. No real email or account credentials are stored for profiles. The profile is shared within this browser preview, not a real signed-in account.
- Settings includes the existing four local room theme previews. The room uses the original room backgrounds and furniture; themed decor is not yet implemented.
- Version 0.2 collection items remain in the same localStorage key. Anime and Manga are separated without changing saved item types. Wishlist is no longer attached to a room cabinet. Keep the same browser and website origin to retain your preview data.

Validation: JavaScript syntax, mocked DOM navigation, sidebar, collection add/edit/delete/rating and migration of category display, Wishlist, profile username saving, theme selection, room section switching, solution paths and asset references checked. API bytes unchanged. Real browser rendering, avatar upload, and .NET compilation remain unverified here.

## UI polish (0.4.0)
- Desktop navigation can be expanded, compact (icon-only) or fully hidden via Focus mode. Mobile retains the sliding drawer. Room panels switch to one room at a time when the available content width is narrow.
- Original assets are unchanged. The room adds CSS floor texture, rugs, plants, better furniture proportions and miniature collection covers/counts. The miniature covers use user-uploaded cover art when available, otherwise a stylised colour block. Room decoration layout is fixed; a full room editor is not included.
- Collections have title/genre/notes search, sorting, and a cabinet/grid toggle. Wishlist has its own search and sorting.
- Item details use larger backdrops and editable status, optional percentage progress, notes and added date (new items only). Existing items keep their IDs, types and original dates if previously present.
- Profile shows counts by category and most frequent genres calculated from local items.
- Data remains in the same browser-local storage keys. No Firebase, external media services, real account system or live Steam prices. Original login and API code/assets are unchanged.
- Verification: static project/asset paths and JavaScript syntax, mocked DOM checks for collection add/edit/delete, searching, grid toggle, status/progress save, navigation modes, wishlist, profile breakdown, theme selection and cabinet mini covers. A real browser engine and .NET SDK are unavailable in this environment; local compilation, visual rendering, and image uploads remain to be verified.

## Room refinement (0.5.0)
- The original metal/techno cabinet now opens Games; the forward-facing wooden cabinet opens Movies & TV. The room uses the existing Android sprites without synthetic miniature cover blocks, plants or rugs. Cabinet labels retain live item counts.
- The original window is displayed at its natural square proportions, with independent theme colouring of the room background so the window remains bright in every theme. The layout and theme colours are web adaptations, not exact Android room themes.
- Change themes directly in the room toolbar or Settings. Both controls stay in sync and the selected theme is saved locally. The room displays a total collected-item count.
- Collection browsing now includes a status filter and title captions in grid view. Items without uploaded artwork use a restrained title card. Wishlist, profile and navigation styling are refined while retaining the original font, gradient and pixel artwork.
- Existing item IDs, browser storage keys, account preview, MVC/API architecture and original assets are retained. Firebase remains disconnected.
- Verification: JavaScript syntax, mocked DOM navigation and collection CRUD, counts, filtering, grid captions, profile, wishlist and synchronized theme controls. Full ASP.NET compilation and real browser rendering remain unverified because the .NET SDK and browser engine are not installed in the editing environment.

## Artwork and room placement (0.6.0)
- Based on the latest supplied web source, including its accessibility and UI-upgrade stylesheet.
- The room follows the preferred screenshot arrangement: computer and Comics on the left, Movies & TV on the upper-right of the first section; Anime and Manga on the upper row of the second section and the new techno Games cabinet in the lower-right.
- The latest transparent techno cabinet is displayed with its original shadow. Its excess transparent margins are handled with CSS; the supplied artwork is not modified.
- New full-screen gradient artwork is used for authentication and for profile, wishlist and settings; the existing sidebar gradient remains unchanged.
- The Gamer room is darker, but the original window remains separately rendered and visible. Artificial mini-cover blocks, plants and rugs are not reintroduced.
- Existing localStorage keys, API, preview sign-in and collection functions are unchanged. No Firebase connection.
