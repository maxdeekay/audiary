# Avatars

## Why

Every user looks the same: a grey icon next to a username. In the feed and in search, people are
hard to tell apart at a glance. Users also have no page of their own: the header button leads to a
Following list, and opening your own Profile redirects there.

## What

- On your own Profile (`/users/<your id>`) you see your avatar, your username, your collections
  and a "Following" link. There is no Follow button.
- Next to your avatar is a "Change avatar" button; tapping the avatar does the same. Either one
  opens the device's photo picker. After you pick a photo it uploads, the avatar shows a spinner,
  and the new avatar appears on your Profile and in the header without a reload.
- When you have an avatar, a "Remove" button is shown. It removes the avatar, and the grey `User`
  icon comes back.
- Uploads may be JPEG, PNG or WebP, up to 5 MB. Anything else, or a file that is not a readable
  image, is rejected and a toast says why. A failed upload leaves the old avatar in place.
- The server crops the middle of the photo to a square, resizes it to 256×256, saves it as WebP
  and drops all metadata, including GPS location.
- Avatars appear wherever a user is shown with a picture: Profile, the user rows in search's People
  tab and the Following list, feed items ("started following" events and, before the username,
  album events) and the header button, which shows your own avatar. A user without an avatar shows
  the grey `User` icon, as today.
- The Following list moves from `/profile` to `/following` and works as it does now. The header
  button goes to your own Profile.

## Decisions

- Avatars are uploaded photos. Picking an album cover as your avatar was considered (no storage
  needed) and turned down: an avatar should be able to show the person.
- One avatar per user, stored in the database in a table of its own, not as a column on users. The
  backend container has no persistent disk, and a separate table keeps image bytes out of every user
  query. The migration only adds a table.
- Server-side processing with ImageSharp (free under its licence for an individual earning under
  $1M a year; no native dependencies): read the image header first and reject very large pixel
  dimensions and multi-frame images before decoding, auto-orient, centre-crop, resize to 256×256,
  encode as WebP with metadata skipped. Validation is by decoding the file, not by trusting the
  client's Content-Type. Pinned to 3.1.12, because 3.2.0 and later fail every build without a Six
  Labors licence key; PNG metadata is skipped when reading to avoid that version's known PNG
  metadata flaw.
- No client-side resizing: iOS Safari cannot produce WebP from a canvas, and the server must
  validate anyway.
- No crop screen. A centre crop is good enough for a few users; a crop UI is the heaviest part of
  most avatar features.
- Allowed inputs are JPEG, PNG and WebP up to 5 MB, with the request size limited on the upload
  endpoint. SVG is never accepted.
- Avatars are served by an anonymous GET endpoint, because a plain `<img>` cannot send the bearer
  token. Anyone with the URL can see an avatar, which is normal for profile images. The response has
  a fixed `image/webp` Content-Type, `X-Content-Type-Options: nosniff` and a long `immutable`
  cache lifetime.
- Responses that carry a user to the frontend gain `avatarUrl`, which is null when there is no
  avatar. The URL includes a version derived from the avatar's last update, so a new avatar shows at
  once and unchanged ones come from cache. Where a response carries two users (a feed item's user
  and target user), each gets its own avatar URL.
- The avatar URL is not put in the JWT, because it would go stale when the avatar changes. The
  header gets your avatar from the backend.
- Avatars are not added to collection pages or collection entry pages, where the owner's name is
  plain text.
- With no avatar, the existing grey `User` icon stays. Initials or generated colours were turned
  down as new design work.
- The glossary term is **Avatar**; "profile picture" is avoided. **Profile** now means your own
  page too, and **Following list** names the page at `/following`.

## Out of scope

- A crop or zoom screen.
- Avatars on collection pages and collection entry pages.
- Sign-up and logout, which do not exist in the frontend today.

## What goes when this ships

- The `/profile` route and its page folder, replaced by the Following list at `/following`.
- The redirect from `/users/<your id>` to `/profile`.
- The repeated inline `User` icon circles in the Profile page, user row and feed item, replaced by
  one shared avatar component.
- The header's highlight rule for `/profile`, and its "Profile" title for that path.

## Phases

- [x] **1. Upload an avatar on your own Profile**: the avatar table and migration, the upload,
  remove and serve endpoints with all the validation and processing above, `avatarUrl` on the
  profile response, the shared avatar component, and `/users/<your id>` showing your own Profile
  with Change avatar, Remove and your collections instead of redirecting. Done when: uploading a
  phone photo on your own Profile shows a 256×256 WebP with no EXIF, served with the caching
  headers; an SVG, a text file renamed `.jpg` and a 6 MB file are each rejected with a toast; Remove
  brings back the grey icon; another user's Profile shows their avatar and a Follow button.
- [x] **2. Following list and header**: the Following list moves to `/following`, linked from your
  own Profile; `/profile` is deleted; the header button goes to your own Profile and shows your
  avatar, updating straight after a change or removal. Done when: `/following` lists and unfollows
  as `/profile` did, `/profile` no longer exists in the code, and changing your avatar updates the
  header without a reload.
- [ ] **3. Avatars everywhere else**: `avatarUrl` on search results, the Following list and feed
  items (user and target user), shown in user rows, "started following" feed items and before the
  username on album events. Done when: each of those places shows the user's avatar, or the grey
  icon for a user without one.
