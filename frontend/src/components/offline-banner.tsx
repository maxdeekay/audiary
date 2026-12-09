import { useSyncExternalStore } from "react";
import { WifiOff } from "lucide-react";

function subscribe(onChange: () => void) {
  window.addEventListener("online", onChange);
  window.addEventListener("offline", onChange);
  return () => {
    window.removeEventListener("online", onChange);
    window.removeEventListener("offline", onChange);
  };
}

function useOnline() {
  return useSyncExternalStore(subscribe, () => navigator.onLine);
}

export default function OfflineBanner() {
  if (useOnline()) return null;

  return (
    <div
      role="status"
      className="flex items-center justify-center gap-2 bg-muted text-muted-foreground text-xs py-1 border-b"
    >
      <WifiOff className="size-3.5" />
      You're offline
    </div>
  );
}
