import { useState } from "react";
import { Image } from "lucide-react";
import { Spinner } from "@/components/ui/spinner";

export default function AlbumCover({
  src,
  alt,
  size = "size-12",
}: {
  src?: string | null;
  alt: string;
  size?: string;
}) {
  // Without a src the <img> never fires load/error, so start in the fallback state.
  const [status, setStatus] = useState<"loading" | "loaded" | "error">(
    src ? "loading" : "error",
  );

  return (
    <div
      className={`${size} rounded bg-muted flex items-center justify-center shrink-0 overflow-hidden`}
    >
      {status === "loading" && <Spinner className="size-4" />}
      {status === "error" && <Image className="size-5 text-muted-foreground" />}
      {src && (
        <img
          src={src}
          alt={alt}
          className={`${size} rounded object-cover ${status === "loaded" ? "" : "hidden"}`}
          onLoad={() => setStatus("loaded")}
          onError={() => setStatus("error")}
        />
      )}
    </div>
  );
}
