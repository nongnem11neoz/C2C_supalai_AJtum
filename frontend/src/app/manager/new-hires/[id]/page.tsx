import { ManagerNewHirePage } from "@/features/progress/ManagerNewHirePage";
import { MissionNotesCard } from "@/features/missions/MissionNotesCard";

export default async function Page({ params }: PageProps<"/manager/new-hires/[id]">) {
  const { id } = await params;
  return (
    <>
      <ManagerNewHirePage newHireId={id} />
      <MissionNotesCard newHireId={id} />
    </>
  );
}
