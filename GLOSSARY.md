# Glossary

The words Audiary uses for its domain, in code, routes and UI text. When a new term is agreed, add
it here in this format. A term says what a thing is, not how it is built.

**Album**: a record release from Deezer (title, artist, cover, genre, release year, UPC,
tracklist). One album row is shared by every user who adds it.

**Track**: one song on an album's tracklist, with its position and length. Avoid: song.

**Collection**: a named list of albums that one user owns, with an optional description. A user
can have many. Avoid: shelf, list, library.

**Collection entry**: one album inside one collection, with the owner's rating, comment, favourite
tracks and position in the collection. In code: `CollectionAlbum`.

**Rating**: a user's score for an album in a collection, from 0 to 10. It belongs to the collection
entry, not to the album.

**Comment**: a user's free-text note on an album in a collection. Avoid: review.

**Favourite track**: a track the user has marked on a collection entry. British spelling.

**Follow**: a one-way link from one user (the follower) to another (the followed user).

**Profile**: a user's page with their username, a Follow button and their collections.

**Activity event**: a record that a user added an album, changed a rating, changed a comment or
started following someone. There is at most one per collection entry and type, and one "started
following" event per followed user.

**Feed**: the activity events of the users you follow, plus events about people who started
following you, newest first.

**Challenge**: a planned feature. Today it is only a placeholder page.
