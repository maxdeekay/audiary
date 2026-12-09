import { createContext } from "react";

export type CollectionContextType = {
  collections: CollectionSummary[];
  isLoading: boolean;
  refresh: () => Promise<void>;
};

export const CollectionContext = createContext<CollectionContextType | null>(
  null,
);

export type CollectionSummary = {
  id: number;
  name: string;
  description: string | null;
  albumCount: number;
  deezerIds: string[];
  createdAt: string;
};

export type CollectionDetail = {
  id: number;
  ownerId: number;
  ownerUsername: string;
  isOwner: boolean;
  name: string;
  description: string | null;
  albums: CollectionAlbum[];
  createdAt: string;
};

export type CollectionAlbum = {
  id: number;
  albumId: number;
  // Null only for old albums that could not be matched to Deezer.
  deezerId: string | null;
  title: string;
  artist: string;
  coverUrl: string | null;
  genre: string | null;
  releaseYear: number;
  rating: number | null;
  position: number;
  addedAt: string;
};

export type CollectionAlbumDetail = {
  id: number;
  ownerId: number;
  ownerUsername: string;
  isOwner: boolean;
  albumId: number;
  // Null only for old albums that could not be matched to Deezer.
  deezerId: string | null;
  title: string;
  artist: string;
  coverUrl: string | null;
  genre: string | null;
  releaseYear: number;
  rating: number | null;
  position: number;
  comment: string | null;
  tracks: Track[];
  addedAt: string;
};

export type Track = {
  id: number;
  title: string;
  position: number;
  length: number | null;
  isFavourite: boolean;
};
