import { MeHome } from "@/features/new-hires/MeHome";
import { WhereYouAreCard } from "@/features/progress/WhereYouAreCard";
import { PeopleCard } from "@/features/people/PeopleCard";
import { TodayCard } from "@/features/schedule/TodayCard";
import { MissionsCard } from "@/features/missions/MissionsCard";

export default function Page() {
  return (
    <>
      <MeHome />
      <WhereYouAreCard />
      <PeopleCard />
      <TodayCard />
      <MissionsCard />
    </>
  );
}
