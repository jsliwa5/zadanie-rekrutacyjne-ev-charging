const DURATIONS = [1, 2, 3, 4, 5, 6] as const;

interface DurationSelectorProps {
  value: number;
  onChange: (hours: number) => void;
  label?: string;
}

export function DurationSelector({
  value,
  onChange,
  label = 'Czas ładowania',
}: DurationSelectorProps) {
  return (
    <div>
      {label && (
        <span className="mb-1.5 block text-xs font-semibold tracking-wide text-slate-600 uppercase">
          {label}
        </span>
      )}
      <div
        className="inline-flex divide-x divide-slate-300 border border-slate-300 bg-white"
        role="group"
        aria-label={label}
      >
        {DURATIONS.map((hours) => {
          const isSelected = value === hours;
          return (
            <button
              key={hours}
              type="button"
              onClick={() => onChange(hours)}
              aria-pressed={isSelected}
              className={`cursor-pointer px-3.5 py-1.5 text-sm font-medium transition-colors ${
                isSelected
                  ? 'bg-blue-700 text-white'
                  : 'bg-white text-slate-700 hover:bg-blue-50 hover:text-blue-800'
              }`}
            >
              {hours} h
            </button>
          );
        })}
      </div>
    </div>
  );
}

