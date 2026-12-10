import { useEffect, useRef, useState, type ChangeEvent } from "react";
import { Link, useParams } from "react-router-dom";
import { Button } from "@/components/ui/button";
import { Spinner } from "@/components/ui/spinner";
import Avatar from "@/components/avatar";
import ErrorState from "@/components/error-state";
import CollectionRow from "@/collections/collection-row";
import { getCurrentUserId } from "@/lib/auth";
import { useOwnAvatar } from "./use-own-avatar";
import AvatarPreview from "./avatar-preview";
import {
  followUser,
  getUserProfile,
  removeAvatar,
  unfollowUser,
  uploadAvatar,
  type UserProfile as UserProfileType,
} from "@/api/users";

export default function UserProfile() {
  const { userId } = useParams<{ userId: string }>();
  const isSelf = Number(userId) === getCurrentUserId();
  const [profile, setProfile] = useState<UserProfileType | null>(null);
  const [isLoading, setIsLoading] = useState(true);
  const [attempt, setAttempt] = useState(0);
  const [isPending, setIsPending] = useState(false);
  const [isAvatarPending, setIsAvatarPending] = useState(false);
  const [isPreviewOpen, setIsPreviewOpen] = useState(false);
  const fileInput = useRef<HTMLInputElement>(null);
  const { setAvatarUrl } = useOwnAvatar();

  useEffect(() => {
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
  }, [userId, attempt]);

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

  async function changeAvatar(update: () => Promise<string | null>) {
    setIsAvatarPending(true);
    try {
      const avatarUrl = await update();
      setProfile((prev) => (prev ? { ...prev, avatarUrl } : prev));
      setAvatarUrl(avatarUrl);
    } catch {
      // The API client already shows an error toast.
    } finally {
      setIsAvatarPending(false);
    }
  }

  function handleAvatarPicked(event: ChangeEvent<HTMLInputElement>) {
    const file = event.target.files?.[0];
    // Cleared so picking the same file again still fires a change.
    event.target.value = "";
    if (!file) return;
    changeAvatar(() => uploadAvatar(file).then((r) => r.avatarUrl));
  }

  function handleRemoveAvatar() {
    changeAvatar(() => removeAvatar().then(() => null));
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
        {isSelf ? (
          <button
            className="relative shrink-0 rounded-full cursor-pointer"
            aria-label="Change avatar"
            disabled={isAvatarPending}
            onClick={() => fileInput.current?.click()}
          >
            <Avatar url={profile.avatarUrl} />
            {isAvatarPending && (
              <div className="absolute inset-0 rounded-full bg-background/60 flex items-center justify-center">
                <Spinner className="size-5" />
              </div>
            )}
          </button>
        ) : profile.avatarUrl ? (
          <>
            <button
              className="shrink-0 rounded-full cursor-pointer"
              aria-label="View avatar"
              onClick={() => setIsPreviewOpen(true)}
            >
              <Avatar url={profile.avatarUrl} />
            </button>
            <AvatarPreview
              url={profile.avatarUrl}
              open={isPreviewOpen}
              onClose={() => setIsPreviewOpen(false)}
            />
          </>
        ) : (
          <Avatar url={profile.avatarUrl} />
        )}
        <div className="flex flex-col gap-2 min-w-0">
          <h2 className="text-lg font-semibold truncate">{profile.username}</h2>
          {isSelf && (
            <div className="flex gap-2">
              <Button
                variant="outline"
                size="sm"
                className="cursor-pointer"
                disabled={isAvatarPending}
                onClick={() => fileInput.current?.click()}
              >
                Change avatar
              </Button>
              {profile.avatarUrl && (
                <Button
                  variant="outline"
                  size="sm"
                  className="cursor-pointer"
                  disabled={isAvatarPending}
                  onClick={handleRemoveAvatar}
                >
                  Remove
                </Button>
              )}
            </div>
          )}
        </div>
        {isSelf ? (
          <>
            <input
              ref={fileInput}
              type="file"
              accept="image/jpeg,image/png,image/webp"
              className="hidden"
              onChange={handleAvatarPicked}
            />
            <Button
              asChild
              variant="outline"
              size="sm"
              className="ml-auto shrink-0"
            >
              <Link to="/following">Following</Link>
            </Button>
          </>
        ) : (
          <Button
            variant="outline"
            size="sm"
            className="ml-auto shrink-0 cursor-pointer"
            disabled={isPending}
            onClick={toggleFollow}
          >
            {profile.isFollowing ? "Unfollow" : "Follow"}
          </Button>
        )}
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
