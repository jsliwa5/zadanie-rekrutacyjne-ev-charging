import { AlertCircle } from 'lucide-react';
import { parseApiError } from '../../api/apiError';

interface ErrorAlertProps {
  error: unknown;
  title?: string;
}

export function ErrorAlert({ error, title }: ErrorAlertProps) {
  const parsed = parseApiError(error);

  return (
    <div
      role="alert"
      className="flex items-start gap-3 border border-red-200 border-l-4 border-l-red-600 bg-red-50/80 p-3.5 text-sm text-red-900"
    >
      <AlertCircle className="mt-0.5 h-4 w-4 shrink-0 text-red-600" />
      <div className="min-w-0 flex-1">
        {title && <p className="font-semibold text-red-900">{title}</p>}
        <p>{parsed.message}</p>
        {parsed.fieldErrors.length > 0 && (
          <ul className="mt-1.5 list-disc space-y-0.5 pl-4 text-xs text-red-700">
            {parsed.fieldErrors.map((msg) => (
              <li key={msg}>{msg}</li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}

