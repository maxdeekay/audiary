import { get } from "./client";

export const ActivityEventType = {
  AlbumAdded: 0,
  RatingChanged: 1,
  CommentChanged: 2,
  StartedFollowing: 3,
} as const;

export type ActivityEventTypeValue =
  (typeof ActivityEventType)[keyof typeof ActivityEventType];

export type FeedItem = {
  id: number;
  type: ActivityEventTypeValue;
  createdAt: string;
  userId: number;
  username: string;
  avatarUrl: string | null;
  collectionId: number | null;
  collectionName: string | null;
  collectionAlbumId: number | null;
  albumId: number | null;
  albumTitle: string | null;
  albumArtist: string | null;
  albumCoverUrl: string | null;
  releaseYear: number | null;
  rating: number | null;
  comment: string | null;
  targetUserId: number | null;
  targetUsername: string | null;
  targetAvatarUrl: string | null;
};

export async function getFeed() {
  return get<FeedItem[]>("/api/feed");
}
