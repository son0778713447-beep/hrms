// src/shared/ui/PageHeader.tsx
import type { ReactNode } from "react";

type Props = { title: string; sub?: ReactNode; actions?: ReactNode };

// Tieu de trang nam NGOAI moi nhanh trang thai: dang tai, rong, loi, co du lieu.
// Dat trong nhanh thi bam F5 se thay tieu de bien mat roi hien lai — trang nhay.
export function PageHeader({ title, sub, actions }: Props) {
  return (
    <header className="page__head">
      <div>
        <h1 className="page__title">{title}</h1>
        {sub ? <p className="page__sub">{sub}</p> : null}
      </div>
      {actions ? <div className="page__actions">{actions}</div> : null}
    </header>
  );
}
