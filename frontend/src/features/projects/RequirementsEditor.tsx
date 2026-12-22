import { Button, Form, InputNumber, Select, Space } from "antd";

export type RequirementValues = { skillId: string; minLevel: number; weight: number; headcount: number };
export function RequirementsEditor({ skills, initialValues, saving, onSave }: { skills: { id: string; name: string }[]; initialValues: RequirementValues[]; saving: boolean; onSave: (values: RequirementValues[]) => void }) {
  return <Form layout="vertical" initialValues={{ requirements: initialValues }} onFinish={values => onSave(values.requirements)} disabled={saving}>
    <Form.List name="requirements" rules={[{ validator: async (_, rows: RequirementValues[]) => {
      if (new Set(rows.map(r => r.skillId)).size !== rows.length) throw new Error("Không chọn trùng kỹ năng.");
    } }]}>{(fields, { add, remove }, { errors }) => <>
      {fields.map(({ key, name }, index) => <fieldset key={key} style={{ border: "1px solid var(--color-border)", borderRadius: 8, marginBottom: 16, padding: 16 }}>
        <legend>Yêu cầu {index + 1}</legend>
        <Form.Item name={[name, "skillId"]} label="Kỹ năng" rules={[{ required: true, message: "Chọn kỹ năng." }]}><Select showSearch optionFilterProp="label" options={skills.map(s => ({ value: s.id, label: s.name }))} /></Form.Item>
        <Space wrap align="start">
          <Form.Item name={[name, "minLevel"]} label="Cấp tối thiểu" rules={[{ required: true, type: "integer", min: 1, max: 5 }]}><InputNumber min={1} max={5} precision={0} /></Form.Item>
          <Form.Item name={[name, "weight"]} label="Trọng số" rules={[{ required: true, type: "number", min: 1, max: 5 }]}><InputNumber min={1} max={5} precision={2} /></Form.Item>
          <Form.Item name={[name, "headcount"]} label="Số người" rules={[{ required: true, type: "integer", min: 1 }]}><InputNumber min={1} precision={0} /></Form.Item>
        </Space>
        <Button danger onClick={() => remove(name)} aria-label={`Xóa yêu cầu ${index + 1}`}>Xóa yêu cầu {index + 1}</Button>
      </fieldset>)}
      <Form.ErrorList errors={errors} />
      <Space wrap><Button onClick={() => add({ minLevel: 1, weight: 1, headcount: 1 })} disabled={saving || fields.length >= 100}>Thêm yêu cầu</Button><Button type="primary" htmlType="submit" loading={saving}>Lưu yêu cầu</Button></Space>
    </>}</Form.List>
  </Form>;
}
