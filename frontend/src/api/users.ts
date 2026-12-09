import { get, post, remove } from "./client";
import type { CollectionSummary } from "@/collections/types";

export type UserSummary = {
  id: number;
  username: string;
  avatarUrl: string | null;
  followedAt: string;
};

export type UserSearchResult = {
  id: number;
  username: string;
  avatarUrl: string | null;
  isFollowing: boolean;
};

export type UserProfile = {
  id: number;
  username: string;
  avatarUrl: string | null;
  isFollowing: boolean;
  collections: CollectionSummary[];
};

export async function getUserProfile(userId: number) {
  return get<UserProfile>(`/api/users/${userId}`);
}

export async function getFollowing() {
  return get<UserSummary[]>("/api/users/following");
}

export async function searchUsers(query: string) {
  return get<UserSearchResult[]>(
    `/api/users/search?query=${encodeURIComponent(query)}`,
  );
}

export async function followUser(targetUserId: number) {
  return post<void>(`/api/users/${targetUserId}/follow`);
}

export async function unfollowUser(targetUserId: number) {
  return remove<void>(`/api/users/${targetUserId}/follow`);
}

export async function uploadAvatar(file: File) {
  return post<{ avatarUrl: string }>("/api/users/avatar", file);
}

export async function removeAvatar() {
  return remove<void>("/api/users/avatar");
}
