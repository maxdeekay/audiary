import type { ReactNode } from "react";
import { Link } from "react-router-dom";
import Avatar from "@/components/avatar";

// Interactive children need `relative` to sit above the row's profile link.
export default function UserRow({
  user,
  children,
}: {
  user: { id: number; username: string; avatarUrl: string | null };
  children?: ReactNode;
}) {
  return (
    <div className="relative flex gap-3 items-center rounded-lg border p-3 transition-colors hover:bg-muted">
      <Link
        to={`/users/${user.id}`}
        aria-label={user.username}
        className="absolute inset-0 rounded-lg"
      />
      <Avatar url={user.avatarUrl} size="sm" />
      <p className="font-medium truncate">{user.username}</p>
      {children}
    </div>
  );
}
