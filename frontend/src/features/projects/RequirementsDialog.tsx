import { useState } from "react";
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query";
import { Alert, Button, Modal, Skeleton, message } from "antd";
import { fetchSkills } from "@/features/profile/api";
import { http, toApiError } from "@/shared/http/client";
import { StateBlock } from "@/shared/ui/StateBlock";
import { fetchProjectRequirements } from "./api";
import { RequirementsEditor, type RequirementValues } from "./RequirementsEditor";

export function RequirementsDialog({ id, name, onClose }: { id: string; name: string; onClose: () => void }) {
  const [open, setOpen] = useState(true);
  const cache = useQueryClient();
  const requirements = useQuery({ queryKey: ["project-requirements", id], queryFn: () => fetchProjectRequirements(id) });
  const skills = useQuery({ queryKey: ["skills"], queryFn: fetchSkills });
  const save = useMutation({
    mutationFn: (values: RequirementValues[]) => http.put(`/proj/projects/${encodeURIComponent(id)}/requirements`, { requirements: values }),
    onSuccess: async () => {
      await cache.invalidateQueries();
      setOpen(false);
      message.success("Đã lưu yêu cầu kỹ năng");
    },
  });
  const error = save.isError ? toApiError(save.error) : null;
  return <Modal open={open} afterClose={onClose} width={700} title={`Yêu cầu kỹ năng — ${name}`} footer={null} onCancel={() => { if (!save.isPending) setOpen(false); }}>
    {error && <Alert type="error" showIcon title={error.detail ?? error.title} />}
    {requirements.isError || skills.isError ? <StateBlock tone="danger" title="Không tải được yêu cầu kỹ năng"
      action={<Button onClick={() => { requirements.refetch(); skills.refetch(); }}>Thử lại</Button>} />
      : requirements.isPending || skills.isPending ? <Skeleton active /> :
        <RequirementsEditor skills={skills.data} initialValues={requirements.data} saving={save.isPending} onSave={save.mutate} />}
  </Modal>;
}
