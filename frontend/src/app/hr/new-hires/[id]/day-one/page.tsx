import { DayOnePage } from "@/features/day-one/DayOnePage";

export default async function Page({ params }: PageProps<"/hr/new-hires/[id]/day-one">) {
  const { id } = await params;
  return (
    <>
      <DayOnePage newHireId={id} />
    </>
  );
}
