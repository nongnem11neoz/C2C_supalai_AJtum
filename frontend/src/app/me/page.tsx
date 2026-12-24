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
      {/* วันนี้ต้องทำอะไรต้องเห็นทันที จึงอยู่ใต้หัวข้อ "สวัสดี..." (decisions Phase 7 ข้อ 8) */}
      <TodayCard />
      <WhereYouAreCard />
      <PeopleCard />
      <MissionsCard />
    </>
  );
}
