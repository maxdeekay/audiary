import { Button } from "@/components/ui/button";

export default function ErrorState({
  message,
  onRetry,
}: {
  message: string;
  onRetry: () => void;
}) {
  return (
    <div className="flex flex-col gap-3 justify-center items-center min-h-full px-6">
      <p className="text-center">{message}</p>
      <Button variant="outline" className="cursor-pointer" onClick={onRetry}>
        Retry
      </Button>
    </div>
  );
}
