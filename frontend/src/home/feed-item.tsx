import { Link } from "react-router-dom";
import { Star } from "lucide-react";
import Avatar from "@/components/avatar";
import AlbumCover from "@/search/album-cover";
import { ActivityEventType, type FeedItem } from "@/api/feed";
import { relativeTime } from "@/lib/relative-time";

export default function FeedItemRow({ item }: { item: FeedItem }) {
  if (item.type === ActivityEventType.StartedFollowing) {
    return (
      <Link
        to={`/users/${item.userId}`}
        className="flex gap-3 items-start rounded-lg border p-3 transition-colors hover:bg-muted"
      >
        <Avatar url={item.avatarUrl} />

        <div className="flex flex-col min-w-0 flex-1">
          <p className="text-sm leading-snug">
            <span className="font-medium">{item.username}</span> started
            following you
          </p>
          <p className="text-xs text-muted-foreground mt-1">
            {relativeTime(item.createdAt)}
          </p>
        </div>
      </Link>
    );
  }

  return (
    <div className="relative flex gap-3 items-start rounded-lg border p-3 transition-colors hover:bg-muted">
      <Link
        to={`/collections/${item.collectionId}/albums/${item.albumId}`}
        aria-label={item.albumTitle ?? "Album"}
        className="absolute inset-0 rounded-lg"
      />
      <AlbumCover src={item.albumCoverUrl} alt={item.albumTitle ?? ""} />

      <div className="flex flex-col min-w-0 flex-1">
        <p className="text-sm leading-snug">
          {/* Sits above the row's album link so the username opens the profile instead. */}
          <Link
            to={`/users/${item.userId}`}
            className="relative font-medium hover:underline"
          >
            <Avatar
              url={item.avatarUrl}
              size="xxs"
              className="inline-flex align-middle mr-1.5 -mt-0.5"
            />
            {item.username}
          </Link>{" "}
          {renderAction(item)}
        </p>

        <p className="text-xs text-muted-foreground mt-0.5 truncate">
          {item.albumArtist}
          {item.releaseYear ? ` · ${item.releaseYear}` : ""}
        </p>

        {item.type === ActivityEventType.CommentChanged && item.comment && (
          <p className="text-sm text-muted-foreground mt-2 line-clamp-2">
            "{item.comment}"
          </p>
        )}

        <p className="text-xs text-muted-foreground mt-1">
          {relativeTime(item.createdAt)}
        </p>
      </div>
    </div>
  );
}

function renderAction(item: FeedItem) {
  switch (item.type) {
    case ActivityEventType.AlbumAdded:
      return (
        <>
          added <span className="italic">{item.albumTitle}</span> to{" "}
          <span className="font-medium">{item.collectionName}</span>
        </>
      );
    case ActivityEventType.RatingChanged:
      return (
        <>
          rated <span className="italic">{item.albumTitle}</span>{" "}
          <span className="inline-flex items-center gap-0.5">
            {item.rating?.toFixed(1) ?? "—"}
            <Star className="size-3 inline fill-amber-300 text-amber-300" />
          </span>
        </>
      );
    case ActivityEventType.CommentChanged:
      return (
        <>
          commented on <span className="italic">{item.albumTitle}</span>
        </>
      );
    default:
      return null;
  }
}
