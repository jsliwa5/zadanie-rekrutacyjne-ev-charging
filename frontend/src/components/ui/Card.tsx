import type { ReactNode } from 'react';

interface CardProps {
  title?: string;
  subtitle?: string;
  headerRight?: ReactNode;
  children: ReactNode;
  className?: string;
}

export function Card({ title, subtitle, headerRight, children, className = '' }: CardProps) {
  return (
    <section className={`border-t-2 border-slate-900 bg-white pt-4 ${className}`}>
      {(title || headerRight) && (
        <div className="mb-4 flex flex-wrap items-start justify-between gap-2 border-b border-slate-200 pb-3">
          <div>
            {title && (
              <h2 className="text-base font-semibold tracking-tight text-slate-950">{title}</h2>
            )}
            {subtitle && <p className="mt-0.5 text-sm text-slate-500">{subtitle}</p>}
          </div>
          {headerRight && <div className="shrink-0">{headerRight}</div>}
        </div>
      )}
      {children}
    </section>
  );
}

