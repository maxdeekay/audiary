import { useContext } from "react";
import { OwnAvatarContext } from "./own-avatar-context";

export function useOwnAvatar() {
  const context = useContext(OwnAvatarContext);
  if (!context)
    throw new Error("useOwnAvatar must be used within OwnAvatarProvider");
  return context;
}
