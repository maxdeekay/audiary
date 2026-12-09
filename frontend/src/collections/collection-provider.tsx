import { useState, useEffect, useCallback, useMemo } from "react";
import { getCollections } from "@/api/collections";
import { CollectionContext } from "./types";
import type { CollectionSummary } from "./types";

export function CollectionProvider({
  children,
}: {
  children: React.ReactNode;
}) {
  const [collections, setCollections] = useState<CollectionSummary[]>([]);
  const [isLoading, setIsLoading] = useState(true);

  // isLoading only covers the initial load, so background refreshes (after
  // adding/creating) don't swap the collections page for a spinner.
  const refresh = useCallback(async () => {
    try {
      const data = await getCollections();
      setCollections(data);
    } catch {
      // The API client already shows an error toast.
    } finally {
      setIsLoading(false);
    }
  }, []);

  useEffect(() => {
    refresh();
  }, [refresh]);

  const value = useMemo(
    () => ({ collections, isLoading, refresh }),
    [collections, isLoading, refresh],
  );

  return (
    <CollectionContext.Provider value={value}>
      {children}
    </CollectionContext.Provider>
  );
}
