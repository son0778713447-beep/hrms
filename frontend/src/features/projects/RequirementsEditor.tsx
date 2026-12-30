import { Button, Form, InputNumber, Select } from "antd";
import { Icon } from "@/shared/ui/Icon";
import "./requirements.css";

export type RequirementValues = { skillId: string; minLevel: number; weight: number; headcount: number };
export function RequirementsEditor({ skills, initialValues, saving, onSave }: { skills: { id: string; name: string }[]; initialValues: RequirementValues[]; saving: boolean; onSave: (values: RequirementValues[]) => void }) {
  const [form] = Form.useForm<{ requirements: RequirementValues[] }>();
  const rows = Form.useWatch("requirements", form) ?? initialValues;
  const total = rows.reduce((count, row) => count + (row.headcount ?? 0), 0);
  return <Form className="skill-form" form={form} layout="vertical" requiredMark={false} initialValues={{ requirements: initialValues }} onFinish={values => onSave(values.requirements)} disabled={saving}>
    <p>Mỗi kỹ năng cần bao nhiêu người? Tổng số người bạn nhập là kế hoạch nhân sự của dự án.</p>
    <Form.List name="requirements" rules={[{ validator: async (_, rows: RequirementValues[]) => {
      const ids = rows.map(r => r.skillId).filter(Boolean);
      if (new Set(ids).size !== ids.length) throw new Error("Không chọn trùng kỹ năng.");
    } }]}>{(fields, { add, remove }, { errors }) => <>
      {!fields.length && <div className="skill-empty">{initialValues.length ? "Lưu lúc này sẽ xóa toàn bộ yêu cầu kỹ năng của dự án." : "Chưa có yêu cầu. Ví dụ: cần 2 người biết SQL từ cấp 3/5."}</div>}
      {fields.map(({ key, name }, index) => {
        const row = rows[name];
        const skill = skills.find(s => s.id === row?.skillId);
        return <fieldset key={key} aria-label={`Yêu cầu ${index + 1}`}>
          <div className="skill-fields">
            <Form.Item name={[name, "skillId"]} label="Kỹ năng" rules={[{ required: true, message: "Chọn kỹ năng." }]}>
              <Select placeholder="Tìm kỹ năng" showSearch={{ optionFilterProp: "label" }} options={skills.map(s => ({
                value: s.id, label: s.name, disabled: rows.some((r, i) => i !== name && r.skillId === s.id),
              }))} />
            </Form.Item>
            <Form.Item name={[name, "headcount"]} label="Số người" rules={[{ required: true, type: "integer", min: 1, message: "Từ 1 người." }]}>
              <InputNumber min={1} precision={0} />
            </Form.Item>
            <Form.Item name={[name, "minLevel"]} label="Cấp tối thiểu" rules={[{ required: true, type: "integer", min: 1, max: 5, message: "Chọn cấp 1–5." }]}>
              <Select options={["Cơ bản", "Có thực hành", "Độc lập", "Nâng cao", "Chuyên gia"].map((label, i) => ({ value: i + 1, label: `${i + 1} · ${label}` }))} />
            </Form.Item>
            <Form.Item name={[name, "weight"]} label="Ưu tiên (1–5)" rules={[{ required: true, type: "number", min: 1, max: 5, message: "Nhập từ 1 đến 5." }]}>
              <InputNumber min={1} max={5} precision={2} changeOnWheel={false} />
            </Form.Item>
          </div>
          <div className="skill-summary">
            <span>{skill && row.headcount && row.minLevel ? `Cần ${row.headcount} người biết ${skill.name} từ cấp ${row.minLevel}/5.` : "Chọn kỹ năng và nhập số người cần."}</span>
            <Button type="text" danger onClick={() => remove(name)} aria-label={`Xóa yêu cầu ${index + 1}`}>Xóa</Button>
          </div>
        </fieldset>;
      })}
      <Form.ErrorList errors={errors} />
      <Button icon={<Icon name="plus" />} onClick={() => add({ minLevel: 1, weight: 1, headcount: 1 })} disabled={saving || fields.length >= 100}>Thêm yêu cầu</Button>
      <p className="skill-help"><b>Ưu tiên</b> càng cao, kỹ năng càng ảnh hưởng đến điểm xếp hạng. Để chỉ tìm người đạt cấp tối thiểu, chọn kỹ năng bắt buộc ở tab Tìm ứng viên.</p>
      <div className="skill-save"><strong>Kế hoạch: {total} người</strong><Button type="primary" htmlType="submit" loading={saving}>Lưu yêu cầu</Button></div>
    </>}</Form.List>
  </Form>;
}
