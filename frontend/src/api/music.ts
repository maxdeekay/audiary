import { get } from "./client";

export type MusicSearchResult = {
  // Exactly one provider id is set, depending on the backend's music provider.
  deezerId?: string;
  musicBrainzId?: string;
  musicBrainzReleaseId?: string;
  title: string;
  artist: string;
  coverUrl?: string;
  genre?: string;
  releaseYear?: number;
};

export function albumKey(album: { deezerId?: string; musicBrainzId?: string }) {
  return album.deezerId ?? album.musicBrainzId ?? "";
}

export async function searchMusic(query: string) {
  return get<MusicSearchResult[]>(
    `/api/music/search?q=${encodeURIComponent(query)}`,
  );
}
