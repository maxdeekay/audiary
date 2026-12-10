import { User } from "lucide-react";
import { apiUrl } from "@/api/client";
import { cn } from "@/lib/utils";

const sizes = {
  xxs: { circle: "size-5", icon: "size-3" },
  xs: { circle: "size-9", icon: "size-5" },
  sm: { circle: "size-10", icon: "size-5" },
  md: { circle: "size-12", icon: "size-6" },
} as const;

export default function Avatar({
  url,
  size = "md",
  className,
}: {
  url: string | null | undefined;
  size?: keyof typeof sizes;
  className?: string;
}) {
  return (
    <span
      className={cn(
        "rounded-full bg-muted flex items-center justify-center shrink-0 overflow-hidden",
        sizes[size].circle,
        className,
      )}
    >
      {url ? (
        <img src={apiUrl(url)} alt="" className="size-full object-cover" />
      ) : (
        <User className={cn("text-muted-foreground", sizes[size].icon)} />
      )}
    </span>
  );
}
