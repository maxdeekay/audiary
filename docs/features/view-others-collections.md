# View each other's collections

## Why

A user can only see their own collections. The feed shows that a friend rated or added an album,
but nothing in it can be opened, and no username leads anywhere. The app's two users follow each
other, so this is the missing half of the social side. Taste comparison, challenges and
year-in-review will build on it later.

## What

- Any signed-in user can open any other user's collections, collection entries, ratings, comments
  and favourite tracks, read-only.
- Album feed items (added, rated, commented) open that album in the collection the activity event
  belongs to. The page shows the owner's current rating and comment, which may differ from the
  value quoted in the feed.
- A username in a feed item, "started following you", a people search row and a Following row
  each open that user's profile. The Follow and Unfollow buttons on those rows still work without
  opening the profile.
- A profile, at `/users/:userId`, shows the username, a Follow or Unfollow button, and the user's
  collections with name and album count. Each collection opens it. A user with no collections
  gets a short empty message. Opening your own profile URL redirects to `/profile`.
- Another user's collection and album pages look like your own but show no edit controls:
  - On the collection page, the long press does not enter edit mode.
  - On the album page, the rating and comment show as plain text, not buttons. When there is no
    comment, no comment block is shown.
  - Favourite tracks show a filled star. Other tracks show no star.
  - The owner's username appears under the title and links to their profile.
  - The back button on another user's collection goes to the owner's profile. The back button on
    their album page goes to that collection, as it does today.
- Another user's album page has an "Add to my collection" button. It opens the existing collection
  picker, which already disables and ticks each of your collections that holds the album. Adding
  works as it does from search.
- An unknown user, collection or collection entry shows the existing load-error state.
- Every write still works only on your own data. Changing a rating or comment, favouriting a
  track, or adding or removing an album in someone else's collection returns 404, as today.

## Decisions

- **Who can view:** any signed-in user can view any user's collections; no follow is required. A
  follow check protects nothing between two users who already follow each other.
- **API shape:** collections stay one resource with one URL. Anyone signed in can read it; only
  the owner can change it.
  - `GET /api/collections/{collectionId}` and `GET /api/collections/{collectionId}/albums/{albumId}`
    no longer filter by the caller.
  - Both responses gain `ownerId`, `ownerUsername` and `isOwner`. The server works out `isOwner`.
  - Writes keep their own owner-filtered lookup. The reads and the write lookup become separate
    methods instead of one filter repeated in each query.
  - Turned down: separate `/api/users/{userId}/collections/...` read endpoints. They would
    duplicate the reads, and the feed's collection and album ids already fit the existing routes.
- **Profile endpoint:** `GET /api/users/{userId}` returns `{ id, username, isFollowing,
  collections }`, or 404 for an unknown user.
  - `collections` uses the same query and response shape as `GET /api/collections`, with the
    owner passed in.
  - Your own id is allowed, with `isFollowing` false.
- **Frontend routes:** everyone uses `/collections/:collectionId` and
  `/collections/:collectionId/albums/:albumId`, and `isOwner` turns edit mode on or off. The new
  `/users/:userId` route redirects to `/profile` when the id is the signed-in user's, which the
  frontend reads from the sign-in token.
- **Lazy track fetch:** may run when someone else views the album. It saves tracks on the shared
  album row, the same data the owner's visit would save.
- **Already-owned state:** no "In your collection" label. The collection picker already shows
  which of your collections hold the album, by Deezer id.
- **"Add to my collection"** appears only on another user's album page, not on the rows of their
  collection page.
- **Your own `/profile`** is unchanged apart from the Following rows becoming links.
- **Visiting** someone's collection creates no activity event and no notification.
- **No migration.** The feed already carries the collection and album ids, and every new field
  comes from existing data.

## Out of scope

- Side-by-side rating comparison and taste stats.
- Reactions or replies.
- Privacy settings.
- Notifications.
- Counts or recent activity on the profile.

## What goes when this ships

- The `UserId == currentUserId` filter in the collection detail and album detail reads.

## Phases

- [ ] **1. Read another user's album from the feed**: the two collection reads accept any owner
  and return `ownerId`, `ownerUsername` and `isOwner`, while writes stay owner-only. Album feed
  items link to the album page. The collection and album pages become read-only when `isOwner` is
  false and show the owner's username as plain text. Done when: as user A, tapping user B's album
  feed item opens B's album with B's rating, comment and filled stars, and nothing on it can be
  edited. Calling PATCH, DELETE or a favourite endpoint on B's data as A returns 404. All checks
  pass.
- [ ] **2. Profiles**: `GET /api/users/{userId}` and the `/users/:userId` page, with the redirect
  for your own id, the empty state and Follow/Unfollow. Feed usernames, "started following you",
  people search rows, Following rows and the owner's username on collection and album pages
  link to the profile. The back button on another user's collection goes to the owner's profile.
  Done when: every one of those entry points opens the right profile, the profile's collections
  open read-only, and `/users/<own id>` lands on `/profile`. All checks pass.
- [ ] **3. Add to my collection**: the button on another user's album page opens the collection
  picker, which disables the collections that already hold the album. Done when: as A, adding B's
  album puts it in the collection A chose, and reopening the picker shows that collection ticked.
  All checks pass.
