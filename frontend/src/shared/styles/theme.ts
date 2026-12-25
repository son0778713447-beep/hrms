// src/shared/styles/theme.ts
// Nguon duy nhat cho theme antd. Bang mau phai khop tokens.css.
// Doi mot mau o day thi phai doi dung mau do o tokens.css.
import type { ThemeConfig } from "antd";

export const THEME: ThemeConfig = {
  token: {
    colorPrimary:  "#087e7b",
    colorInfo:     "#087e7b",
    colorSuccess:  "#276749",
    colorWarning:  "#9c4221",
    colorError:    "#9b2c2c",
    colorTextBase: "#14283e",
    colorBgLayout: "#f3f6fa",
    colorBorder:   "#dde3ea",
    borderRadius:  8,
    fontFamily: '"Be Vietnam Pro", "Segoe UI", system-ui, sans-serif',
    fontSize: 15,
  },
  components: {
    Menu: {
      itemHeight: 46,
      itemBorderRadius: 8,
      itemColor: "#5e738b",
      itemHoverBg: "#f3f6fb",
      itemSelectedBg: "#e9f8f5",
      itemSelectedColor: "#087e7b",
      darkItemBg: "#10273b",
      darkItemColor: "#c4d1df",
      darkItemHoverBg: "#203b4f",
      darkItemSelectedBg: "#1d4956",
    },
    Table: {
      headerBg: "#fafbfd",
      headerColor: "#5e738b",
      headerSplitColor: "transparent",
      rowHoverBg: "#f4fafb",
      borderColor: "#eef1f5",
    },
    Button: { controlHeight: 40, fontWeight: 500 },
    Input:  { controlHeight: 40 },
    Select: { controlHeight: 40 },
  },
};
