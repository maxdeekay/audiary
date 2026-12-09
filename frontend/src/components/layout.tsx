import { Suspense, useState } from "react";
import { Outlet } from "react-router-dom";
import { Toaster } from "sonner";
import Header from "./header";
import BottomNav from "./bottom-nav";
import OfflineBanner from "./offline-banner";
import { Spinner } from "./ui/spinner";
import { CollectionProvider } from "@/collections/collection-provider";
import { OwnAvatarProvider } from "@/users/own-avatar-provider";

export default function Layout() {
  // A page sets this when its back button should go somewhere other than its parent path.
  const [backTo, setBackTo] = useState<string | null>(null);

  return (
    <CollectionProvider>
      <OwnAvatarProvider>
        {/* Side insets only matter in landscape on a notched iPhone (iOS ignores the manifest's
            portrait lock). Top and bottom are handled by the header and the bottom nav. */}
        <div className="flex flex-col h-dvh pl-[env(safe-area-inset-left)] pr-[env(safe-area-inset-right)]">
          <Header backTo={backTo} />
          <OfflineBanner />
          <main className="flex-1 overflow-y-auto overflow-x-hidden px-2">
            {/* Pages are lazy-loaded; this keeps the header and nav on screen while one loads. */}
            <Suspense
              fallback={
                <div className="flex justify-center items-center min-h-full">
                  <Spinner className="size-8" />
                </div>
              }
            >
              <Outlet context={setBackTo} />
            </Suspense>
          </main>
          <BottomNav />
        </div>
        <Toaster
          position="top-center"
          style={{ top: "calc(env(safe-area-inset-top) + 3.5rem)" }}
          toastOptions={{
            classNames: {
              toast: "!bg-background !text-foreground !border !border-border",
              success: "!text-green-500 !border-green-500",
              error: "!text-red-500 !border-red-500",
            },
          }}
        />
      </OwnAvatarProvider>
    </CollectionProvider>
  );
}
