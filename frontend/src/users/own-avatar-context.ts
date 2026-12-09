import { createContext } from "react";

export type OwnAvatarContextType = {
  avatarUrl: string | null;
  setAvatarUrl: (avatarUrl: string | null) => void;
};

export const OwnAvatarContext = createContext<OwnAvatarContextType | null>(
  null,
);
