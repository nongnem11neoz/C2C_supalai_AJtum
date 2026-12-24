import { MeHome } from "@/features/new-hires/MeHome";
import { WhereYouAreCard } from "@/features/progress/WhereYouAreCard";
import { PeopleCard } from "@/features/people/PeopleCard";
import { NewAnswersBanner } from "@/features/people/NewAnswers";
import { TodayCard } from "@/features/schedule/TodayCard";
import { MissionsCard } from "@/features/missions/MissionsCard";

export default function Page() {
  return (
    <>
      <NewAnswersBanner />
      <MeHome />
      <WhereYouAreCard />
      <PeopleCard />
      <TodayCard />
      <MissionsCard />
    </>
  );
}
