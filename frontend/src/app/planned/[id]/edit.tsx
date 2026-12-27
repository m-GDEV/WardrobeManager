import { useLocalSearchParams, useRouter } from 'expo-router';
import type { PlanDetails } from '@/server/api/types.gen';
import { server } from '@/server/session';
import { useCloset } from '@/server/useCloset';
import { useLoad } from '@/server/useLoad';
import { OutfitForm } from '@/ui/outfitForm';
import { Screen } from '@/ui/screen';
import { Failed } from '@/ui/states';

export default function EditPlanned() {
  const router = useRouter();
  const { id } = useLocalSearchParams<{ id: string }>();
  const { data: plan, problem, load } = useLoad<PlanDetails>(`/api/plans/${id}`, 0, { isForm: true });
  const all = useCloset();
  const failed = (!plan && problem) || all.problem;

  return (
    <Screen title="Change" back={`/planned/${id}`}>
      {!!failed && <Failed message={failed} retry={() => { void load(); all.load(); }} />}
      {plan && all.closet && all.lists && (
        <OutfitForm
          closet={all.closet}
          lists={all.lists}
          before={plan.items}
          saveLabel="Save"
          save={async (itemIds) => { await server.put(`/api/plans/${id}/items`, { itemIds }); router.dismissTo(`/planned/${id}`); }}
        />
      )}
    </Screen>
  );
}
