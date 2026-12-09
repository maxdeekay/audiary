import { get } from "./client";

export type MusicSearchResult = {
  deezerId: string;
  title: string;
  artist: string;
  coverUrl?: string;
  genre?: string;
  releaseYear?: number;
  trackCount?: number;
};

export async function searchMusic(query: string) {
  return get<MusicSearchResult[]>(
    `/api/music/search?q=${encodeURIComponent(query)}`,
  );
}
