export type EmployeeValues = {
  code: string; fullName: string; departmentId: string; positionName: string;
  joinedDate: string; isActive: boolean; email?: string | null; phone?: string | null;
};

export function EmployeeEditor({ departments, initialValues, onSave, saving }: {
  departments: { id: string; name: string }[];
  initialValues?: EmployeeValues;
  onSave: (values: EmployeeValues) => void;
  saving: boolean;
}) {
  const required = [{ required: true, whitespace: true, message: "Vui lòng nhập trường này." }];
  return <Form layout="vertical" initialValues={initialValues ?? { isActive: true }} onFinish={onSave} disabled={saving}>
    <Form.Item name="code" label="Mã nhân viên" rules={required}><Input maxLength={20} /></Form.Item>
    <Form.Item name="fullName" label="Họ và tên" rules={required}><Input maxLength={200} /></Form.Item>
    <Form.Item name="departmentId" label="Phòng ban" rules={required}><Select showSearch optionFilterProp="label" options={departments.map(d => ({ value: d.id, label: d.name }))} /></Form.Item>
    <Form.Item name="positionName" label="Vị trí" rules={required}><Input maxLength={120} /></Form.Item>
    <Form.Item name="joinedDate" label="Ngày vào làm" rules={required}><Input type="date" /></Form.Item>
    <Form.Item name="email" label="Email" rules={[{ type: "email", message: "Email không hợp lệ." }]}><Input maxLength={200} /></Form.Item>
    <Form.Item name="phone" label="Điện thoại"><Input maxLength={30} /></Form.Item>
    <Form.Item name="isActive" label="Đang hoạt động" valuePropName="checked"><Switch /></Form.Item>
    <Button type="primary" htmlType="submit" loading={saving}>Lưu nhân viên</Button>
  </Form>;
}
import { Button, Form, Input, Select, Switch } from "antd";
