import { Button, Form, Input, Select, Switch } from "antd";
import { STATUS_LABEL } from "./api";

export type ProjectValues = { code: string; name: string; status: string; startDate: string; endDate: string; projectManagerId: string; requiredPositionName?: string | null; isActive: boolean };
export function ProjectEditor({ managers, initialValues, saving, onSave }: { managers: { id: string; name: string }[]; initialValues?: ProjectValues; saving: boolean; onSave: (values: ProjectValues) => void }) {
  const required = [{ required: true, message: "Vui lòng nhập trường này." }];
  return <Form layout="vertical" initialValues={initialValues ?? { status: "Nhap", isActive: true, projectManagerId: managers.length === 1 ? managers[0].id : undefined }} onFinish={onSave} disabled={saving}>
    <Form.Item name="code" label="Mã dự án" rules={required}><Input maxLength={20} /></Form.Item>
    <Form.Item name="name" label="Tên dự án" rules={required}><Input maxLength={200} /></Form.Item>
    <Form.Item name="projectManagerId" label="Quản lý dự án" rules={required}><Select showSearch optionFilterProp="label" options={managers.map(m => ({ value: m.id, label: m.name }))} /></Form.Item>
    <Form.Item name="status" label="Trạng thái" rules={required}><Select options={Object.entries(STATUS_LABEL).map(([value, label]) => ({ value, label }))} /></Form.Item>
    <Form.Item name="startDate" label="Ngày bắt đầu" rules={required}><Input type="date" /></Form.Item>
    <Form.Item name="endDate" label="Ngày kết thúc" dependencies={["startDate"]} rules={[...required, ({ getFieldValue }) => ({ validator: (_, value) => !value || !getFieldValue("startDate") || value > getFieldValue("startDate") ? Promise.resolve() : Promise.reject(new Error("Ngày kết thúc phải sau ngày bắt đầu.")) })]}><Input type="date" /></Form.Item>
    <Form.Item name="requiredPositionName" label="Vị trí cần"><Input maxLength={120} /></Form.Item>
    <Form.Item name="isActive" label="Đang hoạt động" valuePropName="checked"><Switch /></Form.Item>
    <Button type="primary" htmlType="submit" loading={saving}>Lưu dự án</Button>
  </Form>;
}
