import { useEffect, useState } from "react";
import { getFeed, type FeedItem } from "@/api/feed";
import { Spinner } from "@/components/ui/spinner";
import ErrorState from "@/components/error-state";
import FeedItemRow from "./feed-item";

export default function Home() {
  const [items, setItems] = useState<FeedItem[]>([]);
  const [isLoading, setIsLoading] = useState(true);
  const [hasError, setHasError] = useState(false);
  const [attempt, setAttempt] = useState(0);

  useEffect(() => {
    let cancelled = false;
    (async () => {
      try {
        const data = await getFeed();
        if (!cancelled) setItems(data);
      } catch {
        // The API client already shows an error toast.
        if (!cancelled) setHasError(true);
      } finally {
        if (!cancelled) setIsLoading(false);
      }
    })();
    return () => {
      cancelled = true;
    };
  }, [attempt]);

  function retry() {
    setHasError(false);
    setIsLoading(true);
    setAttempt((a) => a + 1);
  }

  if (isLoading) {
    return (
      <div className="flex justify-center items-center min-h-full">
        <Spinner className="size-8" />
      </div>
    );
  }

  if (hasError) {
    return <ErrorState message="Couldn't load your feed." onRetry={retry} />;
  }

  if (items.length === 0) {
    return (
      <div className="flex flex-col gap-3 justify-center items-center min-h-full px-6">
        <p className="text-center">your feed is quiet</p>
        <p className="text-xs text-muted-foreground text-center">
          follow people to see what they're listening to
        </p>
      </div>
    );
  }

  return (
    <div className="flex flex-col gap-3 py-4">
      {items.map((item) => (
        <FeedItemRow key={item.id} item={item} />
      ))}
    </div>
  );
}
