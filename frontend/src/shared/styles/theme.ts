// src/shared/styles/theme.ts
// Nguon duy nhat cho theme antd. Bang mau phai khop tokens.css.
// Doi mot mau o day thi phai doi dung mau do o tokens.css.
import type { ThemeConfig } from "antd";

export const THEME: ThemeConfig = {
  token: {
    colorPrimary:  "#1f3864",
    colorInfo:     "#1f3864",
    colorSuccess:  "#276749",
    colorWarning:  "#9c4221",
    colorError:    "#9b2c2c",
    colorTextBase: "#1a1a1a",
    colorBgLayout: "#f5f7fb",
    colorBorder:   "#dde3ea",
    borderRadius:  8,
    fontFamily: '"Be Vietnam Pro", "Segoe UI", system-ui, sans-serif',
    fontSize: 14,
  },
  components: {
    Menu: {
      itemHeight: 40,
      itemBorderRadius: 6,
      itemColor: "#5a6472",
      itemHoverBg: "#f3f6fb",
      itemSelectedBg: "#eef2f9",
      itemSelectedColor: "#1f3864",
    },
    Table: {
      headerBg: "#fafbfd",
      headerColor: "#5a6472",
      headerSplitColor: "transparent",
      rowHoverBg: "#eef2f9",
      borderColor: "#eef1f5",
    },
    Button: { controlHeight: 34, fontWeight: 500 },
    Input:  { controlHeight: 34 },
    Select: { controlHeight: 34 },
  },
};
