import { useEffect, useState } from "react";
import { Navigate, useParams } from "react-router-dom";
import { User } from "lucide-react";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import ErrorState from "@/components/error-state";
import CollectionRow from "@/collections/collection-row";
import { getCurrentUserId } from "@/lib/auth";
import {
  followUser,
  getUserProfile,
  unfollowUser,
  type UserProfile as UserProfileType,
} from "@/api/users";

export default function UserProfile() {
  const { userId } = useParams<{ userId: string }>();
  const isSelf = Number(userId) === getCurrentUserId();
  const [profile, setProfile] = useState<UserProfileType | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [attempt, setAttempt] = useState(0);
  const [isPending, setIsPending] = useState(false);

  useEffect(() => {
    if (isSelf) return;
    let cancelled = false;
    (async () => {
      setIsLoading(true);
      try {
        const data = await getUserProfile(Number(userId));
        if (!cancelled) setProfile(data);
      } catch {
        // The API client already shows an error toast.
        if (!cancelled) setProfile(null);
      } finally {
        if (!cancelled) setIsLoading(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [userId, isSelf, attempt]);

  function retry() {
    setIsLoading(true);
    setAttempt((a) => a + 1);
  }

  async function toggleFollow() {
    if (!profile || isPending) return;

    const next = !profile.isFollowing;
    setProfile({ ...profile, isFollowing: next });
    setIsPending(true);

    try {
      if (next) {
        await followUser(profile.id);
      } else {
        await unfollowUser(profile.id);
      }
    } catch {
      setProfile((prev) => (prev ? { ...prev, isFollowing: !next } : prev));
    } finally {
      setIsPending(false);
    }
  }

  if (isSelf) {
    return <Navigate to="/profile" replace />;
  }

  if (isLoading) {
    return (
      <div className="flex justify-center items-center min-h-full">
        <Spinner className="size-8" />
      </div>
    );
  }

  if (!profile) {
    return <ErrorState message="Couldn't load this profile." onRetry={retry} />;
  }

  return (
    <div className="flex flex-col gap-4 py-4">
      <div className="flex gap-3 items-center">
        <div className="size-12 rounded-full bg-muted flex items-center justify-center shrink-0">
          <User className="size-6 text-muted-foreground" />
        </div>
        <h2 className="text-lg font-semibold truncate">{profile.username}</h2>
        <Button
          variant="outline"
          size="sm"
          className="ml-auto shrink-0 cursor-pointer"
          disabled={isPending}
          onClick={toggleFollow}
        >
          {profile.isFollowing ? "Unfollow" : "Follow"}
        </Button>
      </div>

      {profile.collections.length === 0 ? (
        <p className="text-sm text-muted-foreground text-center py-8">
          No collections yet
        </p>
      ) : (
        <div className="flex flex-col gap-3">
          {profile.collections.map((collection) => (
            <CollectionRow key={collection.id} collection={collection} />
          ))}
        </div>
      )}
    </div>
  );
}
