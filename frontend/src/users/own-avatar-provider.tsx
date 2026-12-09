import { useState, useEffect, useMemo } from "react";
import { getUserProfile } from "@/api/users";
import { getCurrentUserId } from "@/lib/auth";
import { OwnAvatarContext } from "./own-avatar-context";

export function OwnAvatarProvider({ children }: { children: React.ReactNode }) {
  const [avatarUrl, setAvatarUrl] = useState<string | null>(null);

  useEffect(() => {
    const userId = getCurrentUserId();
    if (userId === null) return;

    let cancelled = false;
    (async () => {
      try {
        const profile = await getUserProfile(userId);
        if (!cancelled) setAvatarUrl(profile.avatarUrl);
      } catch {
        // The API client already shows an error toast.
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const value = useMemo(() => ({ avatarUrl, setAvatarUrl }), [avatarUrl]);

  return (
    <OwnAvatarContext.Provider value={value}>
      {children}
    </OwnAvatarContext.Provider>
  );
}
