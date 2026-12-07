// src/shared/ui/StateBlock.tsx
import type { ReactNode } from "react";
import { Icon } from "./Icon";
import type { IconName } from "./Icon";

type Props = {
  icon?: IconName;
  tone?: "primary" | "danger";
  title: string;
  detail?: string;
  action?: ReactNode;
};

// Mot khoi dung chung cho trang thai rong va trang thai loi.
// Dung lai o moi trang tuuan 3-5, dung viet lai.
export function StateBlock({
  icon = "inbox",
  tone = "primary",
  title,
  detail,
  action,
}: Props) {
  return (
    <div className="state">
      <span
        className={`state__icon${tone === "danger" ? " state__icon--danger" : ""}`}
      >
        <Icon name={icon} size={26} />
      </span>
      <strong>{title}</strong>
      {detail ? <p className="muted">{detail}</p> : null}
      {action}
    </div>
  );
}
