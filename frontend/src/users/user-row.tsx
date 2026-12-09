import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import { User } from "lucide-react";

// Interactive children need `relative` to sit above the row's profile link.
export default function UserRow({
  user,
  children,
}: {
  user: { id: number; username: string };
  children?: ReactNode;
}) {
  return (
    <div className="relative flex gap-3 items-center rounded-lg border p-3 transition-colors hover:bg-muted">
      <Link
        to={`/users/${user.id}`}
        aria-label={user.username}
        className="absolute inset-0 rounded-lg"
      />
      <div className="size-10 rounded-full bg-muted flex items-center justify-center shrink-0">
        <User className="size-5 text-muted-foreground" />
      </div>
      <p className="font-medium truncate">{user.username}</p>
      {children}
    </div>
  );
}
