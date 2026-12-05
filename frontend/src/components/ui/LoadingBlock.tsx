interface LoadingBlockProps {
  label?: string;
}

export function LoadingBlock({ label = 'Ładowanie danych...' }: LoadingBlockProps) {
  return (
    <div className="flex items-center gap-2.5 py-6 text-sm text-slate-500" role="status">
      <span className="h-4 w-4 animate-spin rounded-full border-2 border-slate-200 border-t-blue-700" />
      <span>{label}</span>
    </div>
  );
}

