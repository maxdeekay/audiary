import { Link } from "react-router-dom";
import { Disc3 } from "lucide-react";
import type { CollectionSummary } from "./types";

export default function CollectionRow({
  collection,
}: {
  collection: CollectionSummary;
}) {
  return (
    <Link
      to={`/collections/${collection.id}`}
      className="flex items-center gap-3 rounded-lg border p-4 hover:bg-muted transition-colors cursor-pointer"
    >
      <Disc3 className="size-5 text-muted-foreground shrink-0" />
      <div>
        <h2 className="font-medium">{collection.name}</h2>
        <p className="text-xs text-muted-foreground mt-1">
          {collection.albumCount}{" "}
          {collection.albumCount === 1 ? "album" : "albums"}
        </p>
      </div>
    </Link>
  );
}
