// src/shared/styles/theme.ts
// Nguon duy nhat cho theme antd. Bang mau phai khop tokens.css.
// Doi mot mau o day thi phai doi dung mau do o tokens.css.
import type { ThemeConfig } from "antd";

export const THEME: ThemeConfig = {
  token: {
    colorPrimary:  "#076bd1",
    colorInfo:     "#076bd1",
    colorSuccess:  "#276749",
    colorWarning:  "#9c4221",
    colorError:    "#9b2c2c",
    colorTextBase: "#20344d",
    colorBgLayout: "#e7f3f8",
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
      itemSelectedBg: "#ecf6ff",
      itemSelectedColor: "#076bd1",
    },
    Table: {
      headerBg: "#fafbfd",
      headerColor: "#5e738b",
      headerSplitColor: "transparent",
      rowHoverBg: "#f2f8ff",
      borderColor: "#eef1f5",
    },
    Button: { controlHeight: 40, fontWeight: 500 },
    Input:  { controlHeight: 40 },
    Select: { controlHeight: 40 },
  },
};
