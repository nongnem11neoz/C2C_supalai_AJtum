import { NewHireHeader } from "@/features/new-hires/NewHireHeader";
import { TaskList } from "@/features/checklist/TaskList";
import { ProgressTimeline } from "@/features/progress/ProgressTimeline";
import { MissionNotesCard } from "@/features/missions/MissionNotesCard";

export default async function Page({ params }: PageProps<"/hr/new-hires/[id]">) {
  const { id } = await params;
  return (
    <>
      <NewHireHeader newHireId={id} />
      <TaskList newHireId={id} />
      <ProgressTimeline newHireId={id} />
      <MissionNotesCard newHireId={id} />
    </>
  );
}
